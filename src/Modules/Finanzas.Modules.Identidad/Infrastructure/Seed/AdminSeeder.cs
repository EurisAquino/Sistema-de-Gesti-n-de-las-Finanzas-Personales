using Finanzas.Modules.Identidad.Domain;
using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Finanzas.Modules.Identidad.Infrastructure.Seed;

/// <summary>
/// Crea el administrador inicial cuando el sistema no tiene ninguno. Las credenciales se leen de la configuración
/// (variables de entorno, User Secrets o un gestor de secretos), nunca del código fuente.
/// Es idempotente: si ya existe un administrador no modifica nada.
/// </summary>
internal sealed class AdminSeeder(
    UserManager<ApplicationUser> userManager,
    IdentidadDbContext db,
    IConfiguration configuration,
    TimeProvider clock,
    ILogger<AdminSeeder> logger)
{
    public const string EmailKey = "ADMIN_EMAIL";
    public const string UserNameKey = "ADMIN_USERNAME";
    public const string PasswordKey = "ADMIN_PASSWORD";
    public const string FirstNameKey = "ADMIN_FIRSTNAME";
    public const string LastNameKey = "ADMIN_LASTNAME";

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if ((await userManager.GetUsersInRoleAsync(Roles.Admin)).Count > 0)
        {
            return;
        }

        var email = configuration[EmailKey];
        var userName = configuration[UserNameKey];
        var password = configuration[PasswordKey];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "No existe ningún administrador. Configure {EmailKey}, {UserNameKey} y {PasswordKey} para crear el administrador inicial.",
                EmailKey, UserNameKey, PasswordKey);
            return;
        }

        if (await userManager.FindByNameAsync(userName) is not null || await userManager.FindByEmailAsync(email) is not null)
        {
            logger.LogError("No se creó el administrador inicial: el usuario o correo configurado ya pertenece a otra cuenta.");
            return;
        }

        var now = clock.AhoraUtc();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var admin = ApplicationUser.Create(userName, email, now);
        admin.EmailConfirmed = true;
        AsegurarExito(await userManager.CreateAsync(admin, password));
        AsegurarExito(await userManager.AddToRoleAsync(admin, Roles.Admin));

        db.UserProfiles.Add(UserProfile.Create(
            admin.Id,
            configuration[FirstNameKey] ?? "Administrador",
            configuration[LastNameKey] ?? "del sistema",
            phone: null,
            now));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Administrador inicial {UserId} creado.", admin.Id);
    }

    private static void AsegurarExito(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            // Solo las descripciones de Identity: nunca la contraseña configurada.
            throw new InvalidOperationException(
                $"No se pudo crear el administrador inicial: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }
    }
}
