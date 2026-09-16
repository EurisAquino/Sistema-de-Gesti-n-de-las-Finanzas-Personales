namespace Finanzas.SharedKernel.Security;

/// <summary>Roles del sistema. Única fuente de los nombres de rol usados en autorización, seed y validaciones.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";

    public static readonly IReadOnlyList<string> All = [Admin, User];

    /// <summary>Devuelve el nombre canónico del rol o <c>null</c> si no existe.</summary>
    public static string? Normalize(string? role) =>
        All.FirstOrDefault(r => string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase));
}

/// <summary>Nombres de las políticas de autorización registradas en el host.</summary>
public static class Policies
{
    /// <summary>Operaciones reservadas a administradores.</summary>
    public const string AdminOnly = nameof(AdminOnly);

    /// <summary>Gestión de cuentas de usuario (crear, editar, roles, estado, contraseñas).</summary>
    public const string CanManageUsers = nameof(CanManageUsers);
}
