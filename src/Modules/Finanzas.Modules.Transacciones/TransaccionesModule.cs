using FluentValidation;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Finanzas.Modules.Transacciones;

public static class TransaccionesModule
{
    /// <remarks>Requiere que otro módulo registre <see cref="ICierrePeriodoConsulta"/>.</remarks>
    public static IServiceCollection AddTransaccionesModule(this IServiceCollection services)
    {
        var assembly = typeof(TransaccionesModule).Assembly;

        services.AddModuleDbContext<TransaccionesDbContext>("__ef_migrations_transacciones");
        services.AddHandlersFromAssembly(assembly);
        services.AddScoped<LimiteEgresosService>();
        services.AddScoped<TransaccionEnriquecedor>();
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddScoped<ITransaccionesApi, TransaccionesApi>();

        return services;
    }

    public static IEndpointRouteBuilder MapTransaccionesModule(this IEndpointRouteBuilder app)
    {
        var transacciones = app.MapGroup("/api/transacciones").WithTags("Transacciones");

        transacciones.MapConsultarTransacciones();
        transacciones.MapResumenTransacciones();
        transacciones.MapConsultarLimiteEgresos();
        transacciones.MapObtenerTransaccion();
        transacciones.MapRegistrarTransaccion();
        transacciones.MapActualizarTransaccion();
        transacciones.MapAnularTransaccion();

        return app;
    }

    /// <summary>Consulta, registro, edición y anulación de las transacciones propias, para cualquier cuenta autenticada.</summary>
    public static IEndpointRouteBuilder MapTransaccionesMiCuenta(this IEndpointRouteBuilder app)
    {
        var mias = app.MapGroup("/api/me/transacciones").WithTags("Mi cuenta").RequireAuthorization();

        mias.MapMisTransacciones();
        mias.MapGestionarMisTransacciones();

        return app;
    }
}
