using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TypeSafe.Sdk.Models;

/// <summary>
/// Serializes and deserializes <see cref="Question"/> instances using the <c>type</c> discriminator
/// (<c>noul</c> / <c>choice</c> / <c>score</c>).
/// </summary>
public sealed class QuestionJsonConverter : JsonConverter<Question>
{
    public override Question Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;

        if (!root.TryGetProperty("type", out var typeProp) || typeProp.ValueKind != JsonValueKind.String)
        {
            throw new JsonException("Question is missing a string 'type' discriminator.");
        }

        var type = typeProp.GetString();
        var raw = root.GetRawText();

        return type switch
        {
            NoulQuestion.TypeName => JsonSerializer.Deserialize<NoulQuestion>(raw, options)!,
            ChoiceQuestion.TypeName => JsonSerializer.Deserialize<ChoiceQuestion>(raw, options)!,
            ScoreQuestion.TypeName => JsonSerializer.Deserialize<ScoreQuestion>(raw, options)!,
            _ => throw new JsonException($"Unknown question type '{type}'."),
        };
    }

    public override void Write(Utf8JsonWriter writer, Question value, JsonSerializerOptions options)
    {
        // Serialize the concrete type to a document, then re-emit with the 'type' discriminator first.
        // The concrete Type property is [JsonIgnore], so we write it explicitly here.
        var json = JsonSerializer.Serialize(value, value.GetType(), options);
        using var doc = JsonDocument.Parse(json);

        writer.WriteStartObject();
        writer.WriteString("type", value.Type);
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (prop.NameEquals("type"))
            {
                continue;
            }

            prop.WriteTo(writer);
        }

        writer.WriteEndObject();
    }
}
