namespace Orchestrator;

/// <summary>
/// The outcome of deciding which agent tools the orchestrator LLM may see for one request.
/// </summary>
/// <param name="Agents">The agents to expose as tools. Empty means "answer directly".</param>
/// <param name="Scores">Per-skill relevance score (0..1), for diagnostics/tracing.</param>
/// <param name="Source">Who decided: <c>typesafe</c>, <c>fallback</c> or <c>all</c>.</param>
public sealed record ToolSelection(
    IReadOnlyList<RemoteAgent> Agents,
    IReadOnlyDictionary<string, double> Scores,
    string Source)
{
    public static ToolSelection All(ToolCatalog catalog, string source = "all") =>
        new(catalog.AllAgents(), new Dictionary<string, double>(), source);
}

/// <summary>Chooses which agent tools to hand to the orchestrator LLM for a given request.</summary>
public interface IToolSelector
{
    Task<ToolSelection> SelectAsync(ToolCatalog catalog, string userMessage, IReadOnlyList<ChatTurn> history, CancellationToken ct);
}

/// <summary>
/// Pass-through selector: exposes every discovered agent. Registered when TypeSafe
/// is not configured, so the POC keeps working without an API key.
/// </summary>
public sealed class AllToolsSelector : IToolSelector
{
    public Task<ToolSelection> SelectAsync(ToolCatalog catalog, string userMessage, IReadOnlyList<ChatTurn> history, CancellationToken ct) =>
        Task.FromResult(ToolSelection.All(catalog));
}

/// <summary>Knobs for TypeSafe-driven tool selection. Bound from the <c>ToolSelection</c> section.</summary>
public sealed class ToolSelectionOptions
{
    public const string SectionName = "ToolSelection";

    /// <summary>TypeSafe model / alias used for scoring.</summary>
    public string Model { get; set; } = "jev-latest";

    /// <summary>Minimum per-skill score (0..1) for that skill's agent to be exposed.</summary>
    public double RelevanceThreshold { get; set; } = 0.6;

    /// <summary>How many prior turns are sent to TypeSafe as conversational state.</summary>
    public int HistoryTurns { get; set; } = 4;

    /// <summary>When scoring yields nothing usable, expose all agents instead of none.</summary>
    public bool FallbackToAllAgents { get; set; } = true;
}
