using Microsoft.AspNetCore.Identity;

namespace Finanzas.Modules.Identidad.Infrastructure.Identity;

/// <summary>Mensajes de Identity en español, coherentes con el resto de la API.</summary>
internal sealed class SpanishIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Crear(nameof(DefaultError), "Ocurrió un error al procesar la cuenta.");

    public override IdentityError ConcurrencyFailure() => Crear(nameof(ConcurrencyFailure), "La cuenta fue modificada por otra operación. Intente de nuevo.");

    public override IdentityError InvalidToken() => Crear(nameof(InvalidToken), "El token no es válido o expiró.");

    public override IdentityError InvalidUserName(string? userName) => Crear(nameof(InvalidUserName), "El nombre de usuario contiene caracteres no permitidos.");

    public override IdentityError InvalidEmail(string? email) => Crear(nameof(InvalidEmail), "El correo electrónico no es válido.");

    public override IdentityError DuplicateUserName(string userName) => Crear(nameof(DuplicateUserName), "Ya existe una cuenta con ese nombre de usuario.");

    public override IdentityError DuplicateEmail(string email) => Crear(nameof(DuplicateEmail), "Ya existe una cuenta con ese correo electrónico.");

    public override IdentityError InvalidRoleName(string? role) => Crear(nameof(InvalidRoleName), "El rol no es válido.");

    public override IdentityError UserAlreadyInRole(string role) => Crear(nameof(UserAlreadyInRole), $"La cuenta ya tiene el rol {role}.");

    public override IdentityError UserNotInRole(string role) => Crear(nameof(UserNotInRole), $"La cuenta no tiene el rol {role}.");

    public override IdentityError PasswordTooShort(int length) => Crear(nameof(PasswordTooShort), $"La contraseña debe tener al menos {length} caracteres.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Crear(nameof(PasswordRequiresUniqueChars), $"La contraseña debe tener al menos {uniqueChars} caracteres distintos.");

    public override IdentityError PasswordRequiresNonAlphanumeric() => Crear(nameof(PasswordRequiresNonAlphanumeric), "La contraseña debe incluir al menos un símbolo.");

    public override IdentityError PasswordRequiresDigit() => Crear(nameof(PasswordRequiresDigit), "La contraseña debe incluir al menos un número.");

    public override IdentityError PasswordRequiresLower() => Crear(nameof(PasswordRequiresLower), "La contraseña debe incluir al menos una letra minúscula.");

    public override IdentityError PasswordRequiresUpper() => Crear(nameof(PasswordRequiresUpper), "La contraseña debe incluir al menos una letra mayúscula.");

    private static IdentityError Crear(string code, string description) => new() { Code = code, Description = description };
}
