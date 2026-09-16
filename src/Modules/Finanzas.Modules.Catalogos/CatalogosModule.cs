using FluentValidation;
using Finanzas.Modules.Catalogos.Contracts;
using Finanzas.Modules.Catalogos.Domain;
using Finanzas.Modules.Catalogos.Features.CatalogosSimples;
using Finanzas.Modules.Catalogos.Features.Egresos;
using Finanzas.Modules.Catalogos.Features.Ingresos;
using Finanzas.Modules.Catalogos.Features.Shared;
using Finanzas.Modules.Catalogos.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Finanzas.Modules.Catalogos;

public static class CatalogosModule
{
    /// <remarks>
    /// Requiere <see cref="Identidad.Contracts.ICuentasApi"/> (nombres de cuentas) y <see cref="Usuarios.Contracts.IUsuariosApi"/>
    /// (usuario financiero de la sesión, dueño de los catálogos personales).
    /// </remarks>
    public static IServiceCollection AddCatalogosModule(this IServiceCollection services)
    {
        var assembly = typeof(CatalogosModule).Assembly;

        services.AddModuleDbContext<CatalogosDbContext>("__ef_migrations_catalogos");
        services.AddHandlersFromAssembly(assembly);
        services.AddScoped(typeof(CatalogoSimpleHandler<>));
        services.AddScoped<AccesoCatalogos>();
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddScoped<ICatalogosApi, CatalogosApi>();

        return services;
    }

    /// <summary>
    /// Catálogos para cualquier cuenta autenticada. Los globales (sin propietario) los ven todos y solo los modifica un
    /// administrador; los personales solo los ve y modifica el usuario financiero dueño, aunque otros usuarios compartan
    /// su cuenta. El administrador ve y edita todos.
    /// </summary>
    public static IEndpointRouteBuilder MapCatalogosModule(this IEndpointRouteBuilder app)
    {
        var catalogos = app.MapGroup("/api/catalogos").RequireAuthorization();

        catalogos.MapCatalogoSimple<TipoEgreso>("tipos-egreso", "Tipos de egreso");
        catalogos.MapCatalogoSimple<TipoIngreso>("tipos-ingreso", "Tipos de ingreso");
        catalogos.MapCatalogoSimple<RenglonEgreso>("renglones-egreso", "Renglones de egreso");
        catalogos.MapCatalogoSimple<TipoPago>("tipos-pago", "Tipos de pago");
        catalogos.MapEgresos();
        catalogos.MapIngresos();

        return app;
    }
}
