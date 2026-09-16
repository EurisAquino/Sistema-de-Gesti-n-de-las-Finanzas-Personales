using FluentValidation;
using Finanzas.Modules.Cortes.Features;
using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Cortes.Infrastructure;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Finanzas.Modules.Cortes;

public static class CortesModule
{
    public static IServiceCollection AddCortesModule(this IServiceCollection services)
    {
        var assembly = typeof(CortesModule).Assembly;

        services.AddModuleDbContext<CortesDbContext>("__ef_migrations_cortes");
        services.AddHandlersFromAssembly(assembly);
        services.AddScoped<CalculadoraCorte>();
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddScoped<ICierrePeriodoConsulta, CierrePeriodoConsulta>();

        return services;
    }

    public static IEndpointRouteBuilder MapCortesModule(this IEndpointRouteBuilder app)
    {
        var cortes = app.MapGroup("/api/cortes").WithTags("Cortes");

        cortes.MapReporteCortes();
        cortes.MapSimularCorte();
        cortes.MapProcesarCorte();
        cortes.MapProcesarLoteCortes();
        cortes.MapRevertirCorte();

        return app;
    }

    /// <summary>Cortes propios (consultar, simular, procesar y revertir el último), para cualquier cuenta autenticada.</summary>
    public static IEndpointRouteBuilder MapCortesMiCuenta(this IEndpointRouteBuilder app)
    {
        var mios = app.MapGroup("/api/me/cortes").WithTags("Mi cuenta").RequireAuthorization();

        mios.MapMisCortes();

        return app;
    }
}
