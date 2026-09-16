using Microsoft.AspNetCore.Identity;

namespace Finanzas.Modules.Identidad.Infrastructure.Identity;

/// <summary>
/// Cuenta de acceso gestionada por ASP.NET Core Identity: credenciales, hash de contraseña, security stamp y lockout.
/// Los datos de negocio viven en <see cref="Domain.UserProfile"/>.
/// </summary>
internal sealed class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>Una cuenta desactivada no puede iniciar sesión y sus sesiones se invalidan.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public static ApplicationUser Create(string userName, string email, DateTime nowUtc) => new()
    {
        Id = Guid.CreateVersion7(),
        UserName = userName.Trim(),
        Email = email.Trim(),
        IsActive = true,
        CreatedAt = nowUtc
    };
}
