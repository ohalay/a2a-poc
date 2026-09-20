using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TypeSafe.Sdk.Models;

/// <summary>
/// Base type for a typed answer. Every answer carries a <see cref="Type"/> matching its question.
/// See https://docs.typesafe.ai/api#answer-types.
/// </summary>
[JsonConverter(typeof(AnswerJsonConverter))]
public abstract class Answer 
{
    /// <summary>The answer type discriminator: <c>noul</c>, <c>choice</c>, or <c>score</c>.</summary>
    [JsonPropertyName("type")]
    public abstract string Type { get; }
}

/// <summary>The yes/no answer on a scale from 0 (no) to 1 (yes).</summary>
public sealed class NoulAnswer : Answer
{
    [JsonIgnore]
    public override string Type => NoulQuestion.TypeName;

    /// <summary>Probability the answer is "yes", from 0 (no) to 1 (yes).</summary>
    [JsonPropertyName("noul")]
    public double Noul { get; set; }
}

/// <summary>The highest-probability option, plus the full distribution and confidence.</summary>
public sealed class ChoiceAnswer : Answer
{
    [JsonIgnore]
    public override string Type => ChoiceQuestion.TypeName;

    /// <summary>The selected option (an option key you defined in the question's criteria).</summary>
    [JsonPropertyName("choice")]
    public string Choice { get; set; } = string.Empty;

    /// <summary>Every option mapped to its probability (values sum to 1).</summary>
    [JsonPropertyName("probabilities")]
    public Dictionary<string, double> Probabilities { get; set; } = new();

    /// <summary>How certain the model is, derived from the probability distribution (0..1).</summary>
    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }
}

/// <summary>The probability-weighted answer across the levels; can land between levels.</summary>
public sealed class ScoreAnswer : Answer
{
    [JsonIgnore]
    public override string Type => ScoreQuestion.TypeName;

    /// <summary>The probability-weighted score; may fall between level indices.</summary>
    [JsonPropertyName("score")]
    public double Score { get; set; }

    /// <summary>Each level index (string key) mapped back to its description.</summary>
    [JsonPropertyName("legend")]
    public Dictionary<string, string> Legend { get; set; } = new();

    /// <summary>Each level index (string key) mapped to its probability (values sum to 1).</summary>
    [JsonPropertyName("probabilities")]
    public Dictionary<string, double> Probabilities { get; set; } = new();

    /// <summary>How certain the model is, derived from the probability distribution (0..1).</summary>
    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }
}
