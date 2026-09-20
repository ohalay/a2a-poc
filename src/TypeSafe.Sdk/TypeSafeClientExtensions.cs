using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace TypeSafe.Sdk;

/// <summary>Options for configuring a TypeSafe client.</summary>
public sealed class TypeSafeClientOptions
{
    /// <summary>The default configuration section name bound by <c>AddTypeSafeClient(IConfiguration)</c>.</summary>
    public const string DefaultSectionName = "TypeSafe";

    /// <summary>The default API base address.</summary>
    public const string DefaultBaseUrl = "https://api.typesafe.ai";

    /// <summary>The bearer API key sent in the <c>Authorization</c> header. Keep this server-side.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The API base address. Defaults to <see cref="DefaultBaseUrl"/>.</summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;
}

/// <summary>
/// A <see cref="DelegatingHandler"/> that attaches the <c>Authorization: Bearer &lt;key&gt;</c> header
/// to every outgoing request.
/// </summary>
public sealed class TypeSafeAuthHandler : DelegatingHandler
{
    private readonly string _apiKey;

    public TypeSafeAuthHandler(string apiKey)
    {
        _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        return base.SendAsync(request, cancellationToken);
    }
}

/// <summary>Factory and DI helpers for building an <see cref="ITypeSafeApi"/> client.</summary>
public static class TypeSafeClientExtensions
{
    /// <summary>
    /// Creates a standalone <see cref="ITypeSafeApi"/> client for non-DI scenarios. The caller owns the
    /// underlying <see cref="HttpClient"/> lifetime for the life of the returned client.
    /// </summary>
    public static ITypeSafeApi CreateClient(string apiKey, string? baseUrl = null)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException("An API key is required.", nameof(apiKey));
        }

        var http = new HttpClient(new TypeSafeAuthHandler(apiKey) { InnerHandler = new HttpClientHandler() })
        {
            BaseAddress = new Uri(baseUrl ?? TypeSafeClientOptions.DefaultBaseUrl),
        };

        return RestService.For<ITypeSafeApi>(http, TypeSafeJson.CreateRefitSettings());
    }

    /// <summary>
    /// Registers <see cref="ITypeSafeApi"/> in the DI container using
    /// <c>IHttpClientFactory</c>, wiring the base URL and bearer auth header.
    /// </summary>
    public static IHttpClientBuilder AddTypeSafeClient(
        this IServiceCollection services, Action<TypeSafeClientOptions> configure)
    {
        if (configure is null)
        {
            throw new ArgumentNullException(nameof(configure));
        }

        var options = new TypeSafeClientOptions();
        configure(options);

        return AddTypeSafeClientCore(services, options);
    }

    /// <summary>
    /// Registers <see cref="ITypeSafeApi"/> by binding <see cref="TypeSafeClientOptions"/> from a
    /// configuration section (default <c>"TypeSafe"</c>). Reads <c>ApiKey</c> and optional
    /// <c>BaseUrl</c>. Because environment variables are part of <see cref="IConfiguration"/>, setting
    /// <c>TypeSafe__ApiKey</c> in the environment binds to <see cref="TypeSafeClientOptions.ApiKey"/>.
    /// </summary>
    public static IHttpClientBuilder AddTypeSafeClient(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = TypeSafeClientOptions.DefaultSectionName)
    {
        if (configuration is null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        var options = new TypeSafeClientOptions();
        configuration.GetSection(sectionName).Bind(options);

        return AddTypeSafeClientCore(services, options);
    }

    private static IHttpClientBuilder AddTypeSafeClientCore(
        IServiceCollection services, TypeSafeClientOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException($"{nameof(TypeSafeClientOptions)}.{nameof(TypeSafeClientOptions.ApiKey)} must be set.");
        }

        if (string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            options.BaseUrl = TypeSafeClientOptions.DefaultBaseUrl;
        }

        return services
            .AddRefitClient<ITypeSafeApi>(TypeSafeJson.CreateRefitSettings())
            .ConfigureHttpClient(c => c.BaseAddress = new Uri(options.BaseUrl))
            .AddHttpMessageHandler(() => new TypeSafeAuthHandler(options.ApiKey));
    }
}
