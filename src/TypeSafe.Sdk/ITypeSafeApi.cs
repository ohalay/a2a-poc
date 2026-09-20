using System.Threading;
using System.Threading.Tasks;
using Refit;
using TypeSafe.Sdk.Models;

namespace TypeSafe.Sdk;

/// <summary>
/// The TypeSafe AI System One HTTP API. Base address: <c>https://api.typesafe.ai</c>.
/// Authentication is a bearer token supplied via the <c>Authorization</c> header
/// (wired by <see cref="TypeSafeClientExtensions"/>).
/// See https://docs.typesafe.ai/api.
/// </summary>
public interface ITypeSafeApi
{
    /// <summary>
    /// Evaluates a <see cref="SystemOneRequest.State"/> against a map of typed questions and returns
    /// one answer per question. <c>POST /v1/systemone</c>.
    /// </summary>
    [Post("/v1/systemone")]
    Task<SystemOneResponse> EvaluateAsync(
        [Body] SystemOneRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the models and aliases the account can send in the <c>model</c> field.
    /// <c>GET /v1/models</c>.
    /// </summary>
    [Get("/v1/models")]
    Task<ModelsResponse> ListModelsAsync(CancellationToken cancellationToken = default);
}
