using Microsoft.AspNetCore.Antiforgery;

namespace Finanzas.Api.Infrastructure;

/// <summary>
/// La sesión viaja en una cookie, así que toda solicitud que modifica estado debe incluir el token anti-CSRF
/// (cabecera X-XSRF-TOKEN obtenida de GET /api/auth/csrf). Se ejecuta después de la autorización para que
/// una solicitud sin sesión o sin permiso siga respondiendo 401/403.
/// </summary>
internal sealed class AntiforgeryValidationMiddleware(
    RequestDelegate next,
    IAntiforgery antiforgery,
    IProblemDetailsService problemDetails,
    ILogger<AntiforgeryValidationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (EsMetodoSeguro(context.Request.Method) || context.GetEndpoint() is null || await antiforgery.IsRequestValidAsync(context))
        {
            await next(context);
            return;
        }

        logger.LogWarning("Solicitud {Method} {Path} rechazada: token anti-CSRF ausente o inválido.", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails =
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Token anti-CSRF inválido",
                Detail = "La solicitud no incluye un token anti-CSRF válido. Recargue la página e intente de nuevo.",
                Extensions = { ["code"] = "auth.csrf_invalido" }
            }
        });
    }

    private static bool EsMetodoSeguro(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method);
}
