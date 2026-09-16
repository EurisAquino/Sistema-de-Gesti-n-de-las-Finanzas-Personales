using Finanzas.SharedKernel.Results;
using Microsoft.AspNetCore.Identity;

namespace Finanzas.Modules.Identidad.Features.Shared;

internal static class UserErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "identidad.usuario_no_encontrado", "No existe el usuario solicitado.");

    public static readonly Error DuplicateEmail = Error.Conflict(
        "identidad.email_duplicado", "Ya existe una cuenta con ese correo electrónico.");

    public static readonly Error DuplicateUserName = Error.Conflict(
        "identidad.username_duplicado", "Ya existe una cuenta con ese nombre de usuario.");

    public static Error RoleNotFound(string? role) => Error.Validation(
        "identidad.rol_invalido", $"El rol '{role}' no existe.");

    /// <summary>Traduce los errores de Identity a errores de la API sin exponer detalles internos.</summary>
    public static Error FromIdentity(IdentityResult result)
    {
        var codigos = result.Errors.Select(e => e.Code).ToHashSet(StringComparer.Ordinal);
        var mensajes = string.Join(" ", result.Errors.Select(e => e.Description));

        if (codigos.Contains(nameof(IdentityErrorDescriber.DuplicateEmail)))
        {
            return DuplicateEmail;
        }

        if (codigos.Contains(nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return DuplicateUserName;
        }

        if (codigos.Any(c => c.StartsWith("Password", StringComparison.Ordinal)))
        {
            return Error.Validation("identidad.password_invalida", mensajes);
        }

        if (codigos.Contains(nameof(IdentityErrorDescriber.ConcurrencyFailure)))
        {
            return Error.Conflict("identidad.concurrencia", mensajes);
        }

        return Error.Validation("identidad.operacion_rechazada", mensajes);
    }
}
