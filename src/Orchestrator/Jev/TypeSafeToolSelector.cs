using System.Diagnostics;
using Microsoft.Extensions.Options;
using TypeSafe.Sdk;
using TypeSafe.Sdk.Models;

namespace Orchestrator;

/// <summary>
/// Decides which agent tools the orchestrator LLM may call, using TypeSafe System One.
/// One <c>POST /v1/systemone</c> call carries a <see cref="ScoreQuestion"/> per skill —
/// "how relevant is this skill to the request?" — scored on a two-level (0..1) scale.
/// An agent is exposed as a tool when any of its skills scores at or above the threshold,
/// so the local tool-calling LLM only ever sees the surviving tools.
/// </summary>
public sealed class TypeSafeToolSelector(
    ITypeSafeApi api,
    IOptions<ToolSelectionOptions> options,
    ILogger<TypeSafeToolSelector> logger) : IToolSelector
{
    private readonly ToolSelectionOptions options = options.Value;

    public async Task<ToolSelection> SelectAsync(
        ToolCatalog catalog,
        string userMessage,
        IReadOnlyList<ChatTurn> history,
        CancellationToken ct)
    {
        if (catalog.HasNoScorableSkills)
        {
            // Nothing to score (no agent advertises a skill) — expose whatever was discovered.
            return ToolSelection.All(catalog, "all");
        }

        using var activity = OrchestrationService.ActivitySource.StartActivity(
            "orchestrate.tool_selection", ActivityKind.Client);
        activity?.SetTag("a2a.tools.candidates", catalog.Skills.Count);

        try
        {
            var response = await api.EvaluateAsync(BuildRequest(catalog, userMessage, history), ct);
            var selection = Interpret(catalog, response);

            activity?.SetTag("a2a.tools.model", response.Model);
            activity?.SetTag("a2a.tools.selected", string.Join(",", selection.Agents.Select(a => a.Card.Name)));
            activity?.SetTag("a2a.tools.source", selection.Source);

            logger.LogInformation(
                "TypeSafe selected {Count} agent(s) [{Selected}] from {Skills} skill(s) (source {Source})",
                selection.Agents.Count,
                string.Join(", ", selection.Agents.Select(a => a.Card.Name)),
                catalog.Skills.Count,
                selection.Source);

            return selection;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Graceful degradation (AGENTS.md): a classifier outage must not break chat —
            // fall back to exposing every agent and let the LLM route as before.
            logger.LogWarning(ex, "TypeSafe tool selection failed; exposing all agents");
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            return ToolSelection.All(catalog, "fallback");
        }
    }

    private SystemOneRequest BuildRequest(ToolCatalog catalog, string userMessage, IReadOnlyList<ChatTurn> history)
    {
        var questions = new Dictionary<string, Question>();

        foreach (var skill in catalog.Skills)
        {
            questions[skill.Key] = new ScoreQuestion
            {
                Instructions = new
                {
                    question = "How relevant is this skill to answering the user's latest request?",
                    skill = skill.Rubric,
                },
                // Two levels → the score is a relevance probability on 0..1.
                Criteria =
                [
                    "Not needed; the request can be answered fully without this skill.",
                    "Needed; the request (or part of it) requires this skill.",
                ],
            };
        }

        var recent = history
            .TakeLast(Math.Max(options.HistoryTurns, 0))
            .Select(t => new { role = t.Role, content = t.Content })
            .ToList();

        return new SystemOneRequest
        {
            Model = options.Model,
            State = new
            {
                latest_user_message = userMessage,
                conversation = recent,
            },
            Questions = questions,
        };
    }

    private ToolSelection Interpret(ToolCatalog catalog, SystemOneResponse response)
    {
        var scores = new Dictionary<string, double>();
        var selected = new List<RemoteAgent>();
        // Per-agent (keyed by card name) skill names that scored high enough. Used to
        // narrow each agent tool's description to only the relevant skills.
        var selectedSkills = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var skill in catalog.Skills)
        {
            if (!response.Answers.TryGetValue(skill.Key, out var answer) || answer is not ScoreAnswer score)
            {
                continue;
            }

            scores[skill.Key] = score.Score;

            if (score.Score >= options.RelevanceThreshold)
            {
                if (!selected.Contains(skill.Agent))
                {
                    selected.Add(skill.Agent);
                }

                var agentName = skill.Agent.Card!.Name!;
                if (!selectedSkills.TryGetValue(agentName, out var kept))
                {
                    kept = [];
                    selectedSkills[agentName] = kept;
                }
                kept.Add(skill.SkillName);
            }
        }

        if (selected.Count > 0)
        {
            var kept = selectedSkills.ToDictionary(
                kvp => kvp.Key,
                kvp => (IReadOnlyList<string>)kvp.Value,
                StringComparer.Ordinal);

            // Agents with no scorable skill can't be judged, so they ride along rather
            // than being silently dropped. They carry no entry in `kept`, so their tool
            // description falls back to the full card text.
            var agents = catalog.UnscorableAgents.Count == 0
                ? selected
                : [.. catalog.UnscorableAgents, .. selected.Where(a => !catalog.UnscorableAgents.Contains(a))];

            return new ToolSelection(agents, scores, "typesafe", kept);
        }

        // Nothing scored high enough: prefer exposing everything over silently
        // crippling the orchestrator (unless explicitly turned off). No narrowing
        // here — All() leaves SelectedSkills empty so tools keep the full card text.
        return options.FallbackToAllAgents
            ? ToolSelection.All(catalog, "fallback") with { Scores = scores }
            : new ToolSelection(catalog.UnscorableAgents, scores, "typesafe", new Dictionary<string, IReadOnlyList<string>>());
    }
}
