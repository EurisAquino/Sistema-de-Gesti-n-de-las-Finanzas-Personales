using FluentValidation;
using Finanzas.Modules.Identidad.Contracts;
using Finanzas.Modules.Identidad.Features.Admin.Users;
using Finanzas.Modules.Identidad.Features.Auth;
using Finanzas.Modules.Identidad.Features.Me;
using Finanzas.Modules.Identidad.Infrastructure;
using Finanzas.Modules.Identidad.Infrastructure.Audit;
using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.Modules.Identidad.Infrastructure.Seed;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Persistence;
using Finanzas.SharedKernel.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Finanzas.Modules.Identidad;

/// <summary>Autenticación (ASP.NET Core Identity con cookies), autorización por roles, perfil propio y administración de cuentas.</summary>
public static class IdentidadModule
{
    public static IServiceCollection AddIdentidadModule(this IServiceCollection services)
    {
        var assembly = typeof(IdentidadModule).Assembly;

        services.AddModuleDbContext<IdentidadDbContext>("__ef_migrations_identidad");
        services.AddIdentidadSecurity();
        services.AddHandlersFromAssembly(assembly);
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddScoped<AuditService>();
        services.AddScoped<ICuentasApi, CuentasApi>();
        services.AddScoped<RoleSeeder>();
        services.AddScoped<AdminSeeder>();

        return services;
    }

    public static IEndpointRouteBuilder MapIdentidadModule(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Autenticación");
        auth.MapGetCsrfToken();
        auth.MapLogin();
        auth.MapLogout();
        auth.MapGetCurrentUser();

        var me = app.MapGroup("/api/me").WithTags("Mi cuenta").RequireAuthorization();
        me.MapGetMyProfile();

        var users = app.MapGroup("/api/admin/users")
            .WithTags("Administración de usuarios")
            .RequireAuthorization(Policies.CanManageUsers)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        users.MapGetUsers();
        users.MapCreateUser();
        users.MapUpdateUserProfile();
        users.MapUpdateCredentials();
        users.MapResetPassword();
        users.MapChangeRole();
        users.MapChangeUserStatus();
        users.MapDeleteUser();

        return app;
    }

    /// <summary>Crea los roles y, si no hay ninguno, el administrador inicial. Seguro de ejecutar en cada arranque.</summary>
    public static async Task SeedIdentidadAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RoleSeeder>().SeedAsync();
        await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync(cancellationToken);
    }
}
