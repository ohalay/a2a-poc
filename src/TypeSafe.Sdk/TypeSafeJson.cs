using System.Text.Json;
using System.Text.Json.Serialization;
using Refit;

namespace TypeSafe.Sdk;

/// <summary>
/// Shared serializer configuration for the TypeSafe SDK. The polymorphic <c>Question</c>/<c>Answer</c>
/// converters are applied via <c>[JsonConverter]</c> attributes on the base types, so this only sets
/// the general serialization policy.
/// </summary>
public static class TypeSafeJson
{
    /// <summary>The <see cref="JsonSerializerOptions"/> the SDK uses for requests and responses.</summary>
    public static JsonSerializerOptions CreateOptions() => new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Refit settings backed by System.Text.Json with the SDK's serializer options.</summary>
    public static RefitSettings CreateRefitSettings() =>
        new(new SystemTextJsonContentSerializer(CreateOptions()));
}
