using TypeSafe.Sdk;

namespace Orchestrator;

/// <summary>
/// DI wiring for TypeSafe-driven tool selection.
/// </summary>
public static class ToolSelectionServiceCollectionExtensions
{
    /// <summary>
    /// Registers the tool-selection pipeline. TypeSafe classifies each incoming request into
    /// a tool category and decides which agents the orchestrator LLM is allowed to call.
    /// Without an API key the POC falls back to exposing every discovered agent (previous behavior).
    /// </summary>
    /// <returns>
    /// <c>true</c> when a TypeSafe API key was found and TypeSafe categorization is active;
    /// <c>false</c> when falling back to exposing all agents.
    /// </returns>
    public static bool AddToolSelection(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ToolSelectionOptions>(
            configuration.GetSection(ToolSelectionOptions.SectionName));

        // Accepts either the flat key (user secrets / env var TypeSafeApiKey) or the
        // SDK's section form (TypeSafe:ApiKey / TypeSafe__ApiKey).
        var typeSafeApiKey = configuration["TypeSafeApiKey"]
            ?? configuration[$"{TypeSafeClientOptions.DefaultSectionName}:ApiKey"];

        if (!string.IsNullOrWhiteSpace(typeSafeApiKey))
        {
            services.AddTypeSafeClient(o =>
            {
                o.ApiKey = typeSafeApiKey;
                o.BaseUrl = configuration["TypeSafeBaseUrl"]
                    ?? configuration[$"{TypeSafeClientOptions.DefaultSectionName}:BaseUrl"]
                    ?? TypeSafeClientOptions.DefaultBaseUrl;
            });

            services.AddSingleton<IToolSelector, TypeSafeToolSelector>();
            return true;
        }

        services.AddSingleton<IToolSelector, AllToolsSelector>();
        return false;
    }
}
