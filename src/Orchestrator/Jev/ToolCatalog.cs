namespace Orchestrator;

/// <summary>
/// One selectable skill, derived from an agent card's skills. The skill is the unit
/// TypeSafe scores for relevance; its owning <see cref="Agent"/> is exposed as a tool
/// when the skill scores high enough.
/// </summary>
/// <param name="Key">Stable, API-safe id. Sent to TypeSafe as the score question id.</param>
/// <param name="Rubric">What the skill does — the text TypeSafe scores the request against.</param>
/// <param name="SkillName">The skill's original (unsanitized) display name from the agent card.</param>
/// <param name="SkillDescription">The skill's description from the agent card, if any.</param>
/// <param name="Agent">The remote agent that provides this skill.</param>
public sealed record ToolSkill(string Key, string Rubric, string SkillName, string? SkillDescription, RemoteAgent Agent);

/// <summary>
/// A flat catalog of the skills advertised by the discovered agents. Card-driven
/// (see AGENTS.md): each skill's name, description and tags become the rubric
/// TypeSafe scores against, so adding an agent needs no orchestrator code change.
/// </summary>
public sealed class ToolCatalog
{
    private readonly List<ToolSkill> skills;

    private ToolCatalog(List<ToolSkill> skills) => this.skills = skills;

    public IReadOnlyList<ToolSkill> Skills => skills;

    public bool IsEmpty => skills.Count == 0;

    /// <summary>Builds one entry per skill of every discovered agent.</summary>
    public static ToolCatalog FromAgents(IReadOnlyCollection<RemoteAgent> agents)
    {
        var result = new List<ToolSkill>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var agent in agents)
        {
            foreach (var skill in agent.Card?.Skills ?? [])
            {
                if (string.IsNullOrWhiteSpace(skill.Name))
                {
                    continue;
                }

                // Ensure unique, API-safe question ids even across same-named skills.
                var key = Sanitize(skill.Name);
                while (!used.Add(key))
                {
                    key += "_";
                }

                result.Add(new ToolSkill(key, BuildRubric(agent, skill.Name, skill.Description, skill.Tags), skill.Name, skill.Description, agent));
            }
        }

        return new ToolCatalog(result);
    }

    /// <summary>All distinct agents in the catalog, in first-seen order.</summary>
    public IReadOnlyList<RemoteAgent> AllAgents()
    {
        var result = new List<RemoteAgent>();
        foreach (var skill in skills)
        {
            if (!result.Contains(skill.Agent))
            {
                result.Add(skill.Agent);
            }
        }
        return result;
    }

    private static string BuildRubric(RemoteAgent agent, string name, string? description, IReadOnlyList<string>? tags)
    {
        var rubric = string.IsNullOrWhiteSpace(description) ? name : $"{name} — {description}";
        rubric = $"{agent.Card?.Name}: {rubric}";

        if (tags is { Count: > 0 })
        {
            rubric += $" (topics: {string.Join(", ", tags)})";
        }

        return rubric;
    }

    /// <summary>Keeps keys safe to use as TypeSafe question ids.</summary>
    private static string Sanitize(string name) =>
        new([.. name.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-')]);
}
