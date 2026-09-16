using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Finanzas.Api.Infrastructure;

internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const int MySqlClaveDuplicada = 1062;
    private const int MySqlDeadlock = 1213;
    private const int MySqlEsperaDeBloqueo = 1205;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            BadHttpRequestException bad => (StatusCodes.Status400BadRequest, "La solicitud no tiene un formato válido.", bad.Message),
            DbUpdateException { InnerException: MySqlException { Number: MySqlClaveDuplicada } } =>
                (StatusCodes.Status409Conflict, "Conflicto con el estado actual", "El registro ya existe o fue modificado por otra operación."),
            // Operaciones concurrentes sobre las mismas filas (p. ej. dos administradores cambiando roles a la vez).
            DbUpdateException { InnerException: MySqlException { Number: MySqlDeadlock or MySqlEsperaDeBloqueo } } or
            MySqlException { Number: MySqlDeadlock or MySqlEsperaDeBloqueo } or
            InvalidOperationException { InnerException: MySqlException { Number: MySqlDeadlock or MySqlEsperaDeBloqueo } } =>
                (StatusCodes.Status409Conflict, "Conflicto con el estado actual", "Otra operación modificó los mismos datos. Intente de nuevo."),
            _ => (StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado.", null)
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Error no controlado en {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Solicitud rechazada en {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = detail }
        });
    }
}
