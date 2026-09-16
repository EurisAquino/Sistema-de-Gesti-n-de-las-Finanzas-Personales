using Finanzas.SharedKernel.Persistence;

namespace Finanzas.Api.Infrastructure;

internal static class DatabaseMigrationExtensions
{
    public static async Task MigrateModuleDatabasesAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Finanzas.Migraciones");

        foreach (var database in scope.ServiceProvider.GetServices<IModuleDatabase>())
        {
            logger.LogInformation("Aplicando migraciones de {Modulo}", database.Nombre);
            await database.MigrateAsync(app.Lifetime.ApplicationStopping);
        }
    }
}
