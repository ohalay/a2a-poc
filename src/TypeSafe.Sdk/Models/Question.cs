using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TypeSafe.Sdk.Models;

/// <summary>
/// Base type for a typed question. A question is one of three concrete types,
/// selected by its <see cref="Type"/> field: <c>noul</c>, <c>choice</c>, or <c>score</c>.
/// See https://docs.typesafe.ai/api#question-types.
/// </summary>
[JsonConverter(typeof(QuestionJsonConverter))]
public abstract class Question
{
    /// <summary>The question type discriminator: <c>noul</c>, <c>choice</c>, or <c>score</c>.</summary>
    [JsonPropertyName("type")]
    public abstract string Type { get; }

    /// <summary>
    /// What the model should judge. May be a plain string, or a structured object/array that
    /// holds the question in one field and referenced data in others.
    /// See https://docs.typesafe.ai/concepts/how-to-build-with-system-one#use-structure-in-the-questions.
    /// </summary>
    [JsonPropertyName("instructions")]
    public object? Instructions { get; set; }
}

/// <summary>
/// A yes/no question. The answer returns the probability that the answer is "yes".
/// See https://docs.typesafe.ai/primitives/noul.
/// </summary>
public sealed class NoulQuestion : Question
{
    public const string TypeName = "noul";

    [JsonIgnore]
    public override string Type => TypeName;

    /// <summary>Optional descriptions of what a "true" (yes) and "false" (no) mean.</summary>
    [JsonPropertyName("criteria")]
    public NoulCriteria? Criteria { get; set; }
}

/// <summary>Optional yes/no criteria for a <see cref="NoulQuestion"/>.</summary>
public sealed class NoulCriteria
{
    /// <summary>What a "yes" (value near 1) means.</summary>
    [JsonPropertyName("true")]
    public string? True { get; set; }

    /// <summary>What a "no" (value near 0) means.</summary>
    [JsonPropertyName("false")]
    public string? False { get; set; }
}

/// <summary>
/// Picks one option from a set you define. The answer returns the chosen option plus the full
/// probability distribution. See https://docs.typesafe.ai/primitives/choice.
/// </summary>
public sealed class ChoiceQuestion : Question
{
    public const string TypeName = "choice";

    [JsonIgnore]
    public override string Type => TypeName;

    /// <summary>
    /// A map of option key to rubric description. Use <c>null</c> for an option that needs no
    /// extra detail. Maximum 255 options.
    /// </summary>
    [JsonPropertyName("criteria")]
    public Dictionary<string, string?> Criteria { get; set; } = new();
}

/// <summary>
/// Rates the state along an ordered rubric you define. The answer returns a probability-weighted
/// value across the levels. See https://docs.typesafe.ai/primitives/score.
/// </summary>
public sealed class ScoreQuestion : Question
{
    public const string TypeName = "score";

    [JsonIgnore]
    public override string Type => TypeName;

    /// <summary>
    /// An ordered array of level descriptions, lowest to highest. At least 2, at most 10 levels.
    /// </summary>
    [JsonPropertyName("criteria")]
    public List<string> Criteria { get; set; } = new();
}
