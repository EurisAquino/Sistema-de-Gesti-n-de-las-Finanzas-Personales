using Finanzas.SharedKernel.Results;
using Microsoft.AspNetCore.Http;

namespace Finanzas.SharedKernel.Web;

public static class ResultHttpExtensions
{
    public static IResult ToProblem(this Error error)
    {
        var (status, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflicto con el estado actual"),
            ErrorType.BusinessRule => (StatusCodes.Status422UnprocessableEntity, "Regla de negocio incumplida"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "No autenticado"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Acceso denegado"),
            _ => (StatusCodes.Status500InternalServerError, "Error inesperado")
        };

        return TypedResults.Problem(
            detail: error.Message,
            statusCode: status,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }

    public static IResult ToOk<T>(this Result<T> result) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();

    public static IResult ToNoContent(this Result result) =>
        result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();

    public static IResult ToCreated<T>(this Result<T> result, HttpContext http, Func<T, int> id) =>
        result.IsSuccess
            ? TypedResults.Created($"{http.Request.Path.Value?.TrimEnd('/')}/{id(result.Value)}", result.Value)
            : result.Error.ToProblem();

    public static IResult ToCreated<T>(this Result<T> result, HttpContext http, Func<T, Guid> id) =>
        result.IsSuccess
            ? TypedResults.Created($"{http.Request.Path.Value?.TrimEnd('/')}/{id(result.Value)}", result.Value)
            : result.Error.ToProblem();
}
