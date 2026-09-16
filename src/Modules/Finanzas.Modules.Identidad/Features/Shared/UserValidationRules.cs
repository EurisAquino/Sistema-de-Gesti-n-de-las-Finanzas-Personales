using FluentValidation;
using Finanzas.Modules.Identidad.Domain;
using Finanzas.SharedKernel.Security;

namespace Finanzas.Modules.Identidad.Features.Shared;

/// <summary>Reglas de validación compartidas por los comandos de cuentas.</summary>
internal static class UserValidationRules
{
    public const int EmailMaxLength = 256;
    public const int UserNameMinLength = 3;
    public const int UserNameMaxLength = 50;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .MaximumLength(EmailMaxLength).WithMessage("El correo electrónico no puede exceder {MaxLength} caracteres.")
            .Matches(@"^[^@\s]+@[^@\s]+\.[^@\s]+$").WithMessage("El correo electrónico no tiene un formato válido.");

    public static IRuleBuilderOptions<T, string> ValidUserName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("El nombre de usuario es obligatorio.")
            .Length(UserNameMinLength, UserNameMaxLength).WithMessage("El nombre de usuario debe tener entre {MinLength} y {MaxLength} caracteres.")
            .Matches("^[a-zA-Z0-9._-]+$").WithMessage("El nombre de usuario solo admite letras, números, punto, guion y guion bajo.");

    public static IRuleBuilderOptions<T, string> ValidNewPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("La contraseña es obligatoria.")
            .Length(PasswordMinLength, PasswordMaxLength).WithMessage("La contraseña debe tener entre {MinLength} y {MaxLength} caracteres.");

    public static IRuleBuilderOptions<T, string> ValidRole<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("El rol es obligatorio.")
            .Must(role => Roles.Normalize(role) is not null).WithMessage($"El rol debe ser uno de: {string.Join(", ", Roles.All)}.");

    public static IRuleBuilderOptions<T, string> ValidFirstName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(UserProfile.FirstNameMaxLength).WithMessage("El nombre no puede exceder {MaxLength} caracteres.");

    public static IRuleBuilderOptions<T, string> ValidLastName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("El apellido es obligatorio.")
            .MaximumLength(UserProfile.LastNameMaxLength).WithMessage("El apellido no puede exceder {MaxLength} caracteres.");

    public static IRuleBuilderOptions<T, string?> ValidPhone<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(UserProfile.PhoneMaxLength).WithMessage("El teléfono no puede exceder {MaxLength} caracteres.")
            .Matches(@"^[0-9+()\-\s]*$").WithMessage("El teléfono solo admite dígitos, espacios y los símbolos + ( ) -.");
}
