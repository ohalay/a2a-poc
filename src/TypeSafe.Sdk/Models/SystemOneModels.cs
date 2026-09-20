using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TypeSafe.Sdk.Models;

/// <summary>
/// The body of a <c>POST /v1/systemone</c> evaluation request.
/// See https://docs.typesafe.ai/api#request-body.
/// </summary>
public sealed class SystemOneRequest
{
    /// <summary>
    /// The content to evaluate. A plain string for text, or structured data (object/array) for
    /// chat logs, records, or the current state of your application.
    /// See https://docs.typesafe.ai/concepts/state.
    /// </summary>
    [JsonPropertyName("state")]
    public object? State { get; set; }

    /// <summary>The model that handles the request. Defaults to <c>jev-latest</c>.</summary>
    [JsonPropertyName("model")]
    public string Model { get; set; } = "jev-latest";

    /// <summary>
    /// A map of typed <see cref="Question"/> objects. You choose each key; answers come back under
    /// the same keys.
    /// </summary>
    [JsonPropertyName("questions")]
    public Dictionary<string, Question> Questions { get; set; } = new();
}

/// <summary>
/// The body of a <c>POST /v1/systemone</c> response — one answer per question.
/// See https://docs.typesafe.ai/api#response-body.
/// </summary>
public sealed class SystemOneResponse
{
    /// <summary>The versioned model ID that performed the evaluation (e.g. <c>jev-1.13.0</c>).</summary>
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    /// <summary>One <see cref="Answer"/> per question, keyed by the same ids used in the request.</summary>
    [JsonPropertyName("answers")]
    public Dictionary<string, Answer> Answers { get; set; } = new();

    /// <summary>Token usage for the request.</summary>
    [JsonPropertyName("usage")]
    public Usage? Usage { get; set; }
}

/// <summary>Token usage for a request.</summary>
public sealed class Usage
{
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; set; }

    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; set; }
}

/// <summary>The response of <c>GET /v1/models</c>. See https://docs.typesafe.ai/models#listing-models.</summary>
public sealed class ModelsResponse
{
    /// <summary>One entry per model or alias.</summary>
    [JsonPropertyName("models")]
    public List<ModelCard> Models { get; set; } = new();
}

/// <summary>A model or alias the account can send in the <c>model</c> field.</summary>
public sealed class ModelCard
{
    /// <summary>The model ID or alias, as accepted by the <c>model</c> field.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>What the model is for.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>When the model or alias was released.</summary>
    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; set; }
}
