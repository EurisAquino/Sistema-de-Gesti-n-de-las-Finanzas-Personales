using FluentValidation;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.Modules.Usuarios.Features;
using Finanzas.Modules.Usuarios.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Finanzas.Modules.Usuarios;

public static class UsuariosModule
{
    /// <remarks>Requiere que el módulo de identidad registre <see cref="Identidad.Contracts.ICuentasApi"/>.</remarks>
    public static IServiceCollection AddUsuariosModule(this IServiceCollection services)
    {
        var assembly = typeof(UsuariosModule).Assembly;

        services.AddModuleDbContext<UsuariosDbContext>("__ef_migrations_usuarios");
        services.AddHandlersFromAssembly(assembly);
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddScoped<UsuarioSesion>();
        services.AddScoped<IUsuariosApi, UsuariosApi>();

        return services;
    }

    /// <summary>Gestión administrativa de usuarios financieros. El host la protege con la política AdminOnly.</summary>
    public static IEndpointRouteBuilder MapUsuariosModule(this IEndpointRouteBuilder app)
    {
        var usuarios = app.MapGroup("/api/usuarios").WithTags("Usuarios");

        usuarios.MapConsultarUsuarios();
        usuarios.MapCrearUsuario();
        usuarios.MapActualizarUsuario();
        usuarios.MapCambiarEstadoUsuario();
        usuarios.MapVincularCuenta();

        return app;
    }

    /// <summary>
    /// Endpoints de autoservicio: cualquier cuenta autenticada consulta únicamente sus propios datos
    /// y, si tiene varios usuarios financieros vinculados, elige con cuál opera la sesión.
    /// </summary>
    public static IEndpointRouteBuilder MapUsuariosMiCuenta(this IEndpointRouteBuilder app)
    {
        var me = app.MapGroup("/api/me").WithTags("Mi cuenta").RequireAuthorization();

        me.MapMiUsuarioFinanciero();

        return app;
    }
}
