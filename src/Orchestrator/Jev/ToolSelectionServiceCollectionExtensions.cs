using TypeSafe.Sdk;

namespace Orchestrator;

/// <summary>
/// DI wiring for TypeSafe-driven tool selection.
/// </summary>
public static class ToolSelectionServiceCollectionExtensions
{
    /// <summary>
    /// Registers the tool-selection pipeline. TypeSafe scores every skill advertised by the
    /// discovered agents against the incoming request and decides which agents the orchestrator
    /// LLM is allowed to call. Without an API key the POC falls back to exposing every
    /// discovered agent (previous behavior).
    /// </summary>
    /// <returns>
    /// <c>true</c> when a TypeSafe API key was found and TypeSafe scoring is active;
    /// <c>false</c> when falling back to exposing all agents. Callers should log this —
    /// a missing key otherwise degrades silently.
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
            })
            // This call sits on the /api/chat critical path, so bound it explicitly rather
            // than inheriting HttpClient's 100s default: if scoring is slow, we want the
            // selector's catch block to degrade to "expose all agents" quickly instead of
            // making the user wait. (ServiceDefaults also applies the standard resilience
            // handler here, whose per-attempt timeout is shorter and retries transient failures.)
            .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(15));

            services.AddSingleton<IToolSelector, TypeSafeToolSelector>();
            return true;
        }

        services.AddSingleton<IToolSelector, AllToolsSelector>();
        return false;
    }
}
