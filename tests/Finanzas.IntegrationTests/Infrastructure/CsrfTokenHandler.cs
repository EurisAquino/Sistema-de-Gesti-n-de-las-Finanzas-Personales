using Finanzas.Modules.Identidad.Features.Auth;

namespace Finanzas.IntegrationTests.Infrastructure;

/// <summary>
/// Reproduce el comportamiento del frontend: obtiene el token anti-CSRF, lo envía en la cabecera de las solicitudes
/// que modifican estado y lo renueva al cambiar la identidad (login, logout o sesión revocada).
/// </summary>
internal sealed class CsrfTokenHandler : DelegatingHandler
{
    private const string Cabecera = "X-XSRF-TOKEN";
    private string? _token;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (EsMetodoSeguro(request.Method))
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var response = await EnviarConTokenAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.BadRequest &&
            (await response.Content.ReadAsStringAsync(cancellationToken)).Contains("auth.csrf_invalido", StringComparison.Ordinal))
        {
            // El token pertenecía a otra identidad (p. ej. la sesión fue revocada): se pide uno nuevo y se reintenta una vez.
            _token = null;
            response.Dispose();
            response = await EnviarConTokenAsync(request, cancellationToken);
        }

        if (request.RequestUri!.AbsolutePath is "/api/auth/login" or "/api/auth/logout")
        {
            _token = null;
        }

        return response;
    }

    private async Task<HttpResponseMessage> EnviarConTokenAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _token ??= await ObtenerTokenAsync(request.RequestUri!, cancellationToken);
        request.Headers.Remove(Cabecera);
        request.Headers.Add(Cabecera, _token);
        return await base.SendAsync(request, cancellationToken);
    }

    private async Task<string> ObtenerTokenAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Get, new Uri(uri, "/api/auth/csrf"));
        using var respuesta = await base.SendAsync(solicitud, cancellationToken);
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken))!.Token;
    }

    private static bool EsMetodoSeguro(HttpMethod method) =>
        method == HttpMethod.Get || method == HttpMethod.Head || method == HttpMethod.Options;
}
