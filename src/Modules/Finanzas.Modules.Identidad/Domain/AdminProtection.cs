using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;

namespace Finanzas.Modules.Identidad.Domain;

/// <summary>Estado de la cuenta afectada por una operación administrativa crítica.</summary>
/// <param name="ActorUserId">Administrador que ejecuta la operación.</param>
/// <param name="TargetUserId">Cuenta afectada.</param>
/// <param name="TargetIsActiveAdmin">La cuenta afectada es hoy un administrador activo.</param>
/// <param name="ActiveAdmins">Cantidad total de administradores activos, incluida la cuenta afectada.</param>
internal readonly record struct AdminOperationContext(Guid ActorUserId, Guid TargetUserId, bool TargetIsActiveAdmin, int ActiveAdmins)
{
    public bool IsSelf => ActorUserId == TargetUserId;

    /// <summary>La operación dejaría al sistema sin administradores activos.</summary>
    public bool RemovesLastActiveAdmin => TargetIsActiveAdmin && ActiveAdmins <= 1;
}

/// <summary>Reglas que impiden que un administrador deje el sistema sin acceso administrativo.</summary>
internal static class AdminProtection
{
    public static Error? CanChangeRole(AdminOperationContext context, string newRole) =>
        newRole != Roles.Admin && context.RemovesLastActiveAdmin ? AdminProtectionErrors.LastAdmin : null;

    public static Error? CanDeactivate(AdminOperationContext context) =>
        context.IsSelf ? AdminProtectionErrors.SelfDeactivation
        : context.RemovesLastActiveAdmin ? AdminProtectionErrors.LastAdmin
        : null;

    public static Error? CanDelete(AdminOperationContext context) =>
        context.IsSelf ? AdminProtectionErrors.SelfDeletion
        : context.RemovesLastActiveAdmin ? AdminProtectionErrors.LastAdmin
        : null;
}

internal static class AdminProtectionErrors
{
    public static readonly Error LastAdmin = Error.BusinessRule(
        "identidad.ultimo_administrador",
        "La operación dejaría al sistema sin administradores activos.");

    public static readonly Error SelfDeactivation = Error.BusinessRule(
        "identidad.auto_desactivacion",
        "No puede desactivar su propia cuenta.");

    public static readonly Error SelfDeletion = Error.BusinessRule(
        "identidad.auto_eliminacion",
        "No puede eliminar su propia cuenta.");
}
