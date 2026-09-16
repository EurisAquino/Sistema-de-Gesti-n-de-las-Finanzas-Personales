namespace Finanzas.SharedKernel.Security;

/// <summary>
/// Identidad del usuario autenticado en la solicitud actual, obtenida de sus claims.
/// Los casos de uso dependen de esta abstracción y nunca de HttpContext ni de identificadores enviados por el cliente.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Identificador del usuario autenticado (claim NameIdentifier).</summary>
    /// <exception cref="InvalidOperationException">Si la solicitud no está autenticada.</exception>
    Guid UserId { get; }

    string? Email { get; }

    string? UserName { get; }

    IReadOnlyCollection<string> Roles { get; }

    bool IsAdmin { get; }

    /// <summary>
    /// Usuario financiero que la sesión eligió entre los vinculados a su cuenta, o <c>null</c> si no eligió ninguno.
    /// Es solo la preferencia guardada en la cookie: el módulo de usuarios verifica en cada solicitud que siga vinculado.
    /// </summary>
    int? UsuarioFinancieroId { get; }

    bool IsInRole(string role);
}

/// <summary>Claims propios de la aplicación que se agregan a la cookie de sesión.</summary>
public static class FinanzasClaimTypes
{
    public const string UsuarioFinanciero = "finanzas:usuario_financiero";
}
