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
    private readonly List<RemoteAgent> agents;
    private readonly List<RemoteAgent> unscorable;

    private ToolCatalog(List<ToolSkill> skills, List<RemoteAgent> agents, List<RemoteAgent> unscorable)
    {
        this.skills = skills;
        this.agents = agents;
        this.unscorable = unscorable;
    }

    /// <summary>One entry per advertised skill — the units TypeSafe scores.</summary>
    public IReadOnlyList<ToolSkill> Skills => skills;

    /// <summary>
    /// Every discovered agent in discovery order, whether or not it advertises skills.
    /// Tracked separately from <see cref="Skills"/> so an agent with an empty card
    /// <c>Skills</c> array is still exposable instead of silently vanishing.
    /// </summary>
    public IReadOnlyList<RemoteAgent> Agents => agents;

    /// <summary>
    /// Agents advertising no usable skill. TypeSafe has nothing to score for them, so they
    /// are always exposed — absence of evidence is not evidence of irrelevance.
    /// </summary>
    public IReadOnlyList<RemoteAgent> UnscorableAgents => unscorable;

    /// <summary>True when no agent advertises a scorable skill, so there is nothing to score.</summary>
    public bool HasNoScorableSkills => skills.Count == 0;

    /// <summary>Builds one entry per skill of every discovered agent.</summary>
    public static ToolCatalog FromAgents(IReadOnlyCollection<RemoteAgent> agents)
    {
        var result = new List<ToolSkill>();
        var allAgents = new List<RemoteAgent>();
        var unscorable = new List<RemoteAgent>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var agent in agents)
        {
            allAgents.Add(agent);
            var skillsBefore = result.Count;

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

            if (result.Count == skillsBefore)
            {
                unscorable.Add(agent);
            }
        }

        return new ToolCatalog(result, allAgents, unscorable);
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
