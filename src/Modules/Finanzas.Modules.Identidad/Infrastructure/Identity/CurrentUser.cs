using System.Globalization;
using System.Security.Claims;
using Finanzas.SharedKernel.Security;
using Microsoft.AspNetCore.Http;
using RoleNames = Finanzas.SharedKernel.Security.Roles;

namespace Finanzas.Modules.Identidad.Infrastructure.Identity;

/// <summary>Obtiene la identidad de los claims emitidos por Identity en la cookie de sesión.</summary>
internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid UserId =>
        IsAuthenticated && Guid.TryParse(Principal!.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new InvalidOperationException("La solicitud no tiene un usuario autenticado.");

    public string? Email => IsAuthenticated ? Principal!.FindFirstValue(ClaimTypes.Email) : null;

    public string? UserName => IsAuthenticated ? Principal!.FindFirstValue(ClaimTypes.Name) : null;

    public IReadOnlyCollection<string> Roles =>
        IsAuthenticated ? Principal!.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct().ToArray() : [];

    public bool IsAdmin => IsInRole(RoleNames.Admin);

    public int? UsuarioFinancieroId =>
        IsAuthenticated && int.TryParse(Principal!.FindFirstValue(FinanzasClaimTypes.UsuarioFinanciero), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : null;

    public bool IsInRole(string role) => IsAuthenticated && Principal!.IsInRole(role);
}
