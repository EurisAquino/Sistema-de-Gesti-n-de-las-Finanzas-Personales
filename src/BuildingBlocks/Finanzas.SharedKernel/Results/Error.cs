namespace Finanzas.SharedKernel.Results;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    BusinessRule,
    Unauthorized,
    Forbidden
}

/// <summary>Error de negocio esperado. Las excepciones se reservan para fallos inesperados.</summary>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error BusinessRule(string code, string message) => new(code, message, ErrorType.BusinessRule);

    /// <summary>La solicitud no está autenticada o las credenciales no son válidas (401).</summary>
    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    /// <summary>La solicitud está autenticada pero no tiene permiso para la operación (403).</summary>
    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
}
