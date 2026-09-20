using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TypeSafe.Sdk.Models;

/// <summary>
/// Deserializes <see cref="Answer"/> instances using the <c>type</c> discriminator
/// (<c>noul</c> / <c>choice</c> / <c>score</c>). Also supports serialization for round-tripping.
/// </summary>
public sealed class AnswerJsonConverter : JsonConverter<Answer>
{
    public override Answer Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;

        if (!root.TryGetProperty("type", out var typeProp) || typeProp.ValueKind != JsonValueKind.String)
        {
            throw new JsonException("Answer is missing a string 'type' discriminator.");
        }

        var type = typeProp.GetString();
        var raw = root.GetRawText();

        return type switch
        {
            NoulQuestion.TypeName => JsonSerializer.Deserialize<NoulAnswer>(raw, options)!,
            ChoiceQuestion.TypeName => JsonSerializer.Deserialize<ChoiceAnswer>(raw, options)!,
            ScoreQuestion.TypeName => JsonSerializer.Deserialize<ScoreAnswer>(raw, options)!,
            _ => throw new JsonException($"Unknown answer type '{type}'."),
        };
    }

    public override void Write(Utf8JsonWriter writer, Answer value, JsonSerializerOptions options)
    {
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
