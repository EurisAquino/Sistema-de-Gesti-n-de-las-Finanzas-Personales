using Finanzas.SharedKernel.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Finanzas.Modules.Identidad.Infrastructure.Seed;

/// <summary>Crea los roles del sistema que no existan. Es idempotente.</summary>
internal sealed class RoleSeeder(RoleManager<IdentityRole<Guid>> roleManager, ILogger<RoleSeeder> logger)
{
    public async Task SeedAsync()
    {
        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.CreateVersion7() });
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo crear el rol {role}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
            }

            logger.LogInformation("Rol {Rol} creado.", role);
        }
    }
}
