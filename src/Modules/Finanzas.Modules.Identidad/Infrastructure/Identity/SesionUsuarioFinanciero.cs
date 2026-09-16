using System.Globalization;
using System.Security.Claims;
using Finanzas.SharedKernel.Security;
using Microsoft.AspNetCore.Identity;

namespace Finanzas.Modules.Identidad.Infrastructure.Identity;

/// <summary>
/// Conserva en la cookie de sesión el usuario financiero elegido por la cuenta. Identity reconstruye el principal
/// al renovar la cookie (security stamp, cambio de credenciales) y descartaría este claim si no se copiara.
/// </summary>
internal static class SesionUsuarioFinanciero
{
    public static Claim Claim(int usuarioId) =>
        new(FinanzasClaimTypes.UsuarioFinanciero, usuarioId.ToString(CultureInfo.InvariantCulture));

    /// <summary>Reemite la cookie de la cuenta indicando con qué usuario financiero opera.</summary>
    public static Task IniciarConUsuarioFinancieroAsync(this SignInManager<ApplicationUser> signInManager, ApplicationUser user, int usuarioId) =>
        signInManager.SignInWithClaimsAsync(user, isPersistent: false, [Claim(usuarioId)]);

    /// <summary>Equivale a <see cref="SignInManager{TUser}.RefreshSignInAsync"/> sin perder el usuario financiero elegido.</summary>
    public static Task RefrescarSesionAsync(this SignInManager<ApplicationUser> signInManager, ApplicationUser user, ICurrentUser currentUser) =>
        currentUser.UsuarioFinancieroId is { } usuarioId
            ? signInManager.IniciarConUsuarioFinancieroAsync(user, usuarioId)
            : signInManager.RefreshSignInAsync(user);

    /// <summary>Copia el claim al principal renovado por la validación periódica del security stamp.</summary>
    public static Task CopiarAlRenovar(SecurityStampRefreshingPrincipalContext context)
    {
        var claim = context.CurrentPrincipal?.FindFirst(FinanzasClaimTypes.UsuarioFinanciero);
        if (claim is not null && context.NewPrincipal?.Identity is ClaimsIdentity identidad && !identidad.HasClaim(c => c.Type == claim.Type))
        {
            identidad.AddClaim(new Claim(claim.Type, claim.Value));
        }

        return Task.CompletedTask;
    }
}
