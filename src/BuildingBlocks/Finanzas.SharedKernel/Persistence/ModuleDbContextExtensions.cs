using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySql.EntityFrameworkCore.Extensions;

namespace Finanzas.SharedKernel.Persistence;

/// <summary>Permite al host aplicar las migraciones de cada módulo sin conocer sus DbContext.</summary>
public interface IModuleDatabase
{
    string Nombre { get; }

    Task MigrateAsync(CancellationToken cancellationToken);
}

internal sealed class ModuleDatabase<TContext>(TContext context) : IModuleDatabase
    where TContext : DbContext
{
    public string Nombre => typeof(TContext).Name;

    public Task MigrateAsync(CancellationToken cancellationToken) => context.Database.MigrateAsync(cancellationToken);
}

public static class ModuleDbContextExtensions
{
    public const string ConnectionStringName = "Finanzas";

    /// <summary>
    /// Registra el DbContext de un módulo. Todos comparten la base de datos pero cada uno
    /// mantiene su propia tabla de historial de migraciones para evolucionar de forma independiente.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(this IServiceCollection services, string migrationsHistoryTable)
        where TContext : DbContext
    {
        services.AddDbContext<TContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException($"No se configuró la cadena de conexión '{ConnectionStringName}'.");
            }

            options.UseMySQL(connectionString, mysql => mysql.MigrationsHistoryTable(migrationsHistoryTable));
        });

        services.AddScoped<IModuleDatabase, ModuleDatabase<TContext>>();
        return services;
    }
}
