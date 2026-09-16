using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Identidad.Features.Auth;

public sealed record CsrfTokenResponse(string Token);

internal static class GetCsrfTokenEndpoint
{
    /// <summary>
    /// Emite el token anti-CSRF (cookie + valor para la cabecera X-XSRF-TOKEN). El token queda asociado a la
    /// identidad actual, por lo que el cliente debe pedir uno nuevo después de iniciar o cerrar sesión.
    /// </summary>
    public static void MapGetCsrfToken(this IEndpointRouteBuilder auth) =>
        auth.MapGet("/csrf", (HttpContext http, IAntiforgery antiforgery) =>
            {
                var tokens = antiforgery.GetAndStoreTokens(http);
                http.Response.Headers.CacheControl = "no-store";
                return TypedResults.Ok(new CsrfTokenResponse(tokens.RequestToken!));
            })
            .AllowAnonymous();
}
