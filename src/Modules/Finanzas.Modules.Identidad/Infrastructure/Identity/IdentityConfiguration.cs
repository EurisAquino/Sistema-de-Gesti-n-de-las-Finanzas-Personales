using System.Threading.RateLimiting;
using Finanzas.SharedKernel.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Finanzas.Modules.Identidad.Infrastructure.Identity;

/// <summary>Parámetros de seguridad configurables en la sección <c>Auth</c>.</summary>
internal sealed class AuthSettings
{
    public const string SectionName = "Auth";

    /// <summary><c>Always</c> fuera de desarrollo: la cookie solo viaja por HTTPS.</summary>
    public CookieSecurePolicy CookieSecurePolicy { get; set; } = CookieSecurePolicy.Always;

    /// <summary><c>Strict</c> cuando frontend y API comparten sitio; use <c>None</c> (con HTTPS) si están en dominios distintos.</summary>
    public SameSiteMode CookieSameSite { get; set; } = SameSiteMode.Strict;

    public TimeSpan SessionDuration { get; set; } = TimeSpan.FromHours(8);

    /// <summary>Cada cuánto se revalida el security stamp: acota el tiempo que sobrevive una sesión revocada.</summary>
    public TimeSpan SecurityStampValidationInterval { get; set; } = TimeSpan.FromMinutes(1);

    public int MaxFailedAccessAttempts { get; set; } = 5;

    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(15);

    public int LoginPermitLimit { get; set; } = 10;

    public TimeSpan LoginWindow { get; set; } = TimeSpan.FromMinutes(1);
}

internal static class IdentityConfiguration
{
    public const string AuthCookieName = "finanzas.auth";
    public const string CsrfCookieName = "finanzas.csrf";
    public const string CsrfHeaderName = "X-XSRF-TOKEN";
    public const string LoginRateLimitPolicy = "auth-login";

    public static IServiceCollection AddIdentidadSecurity(this IServiceCollection services)
    {
        services.AddOptions<AuthSettings>().BindConfiguration(AuthSettings.SectionName);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentidadDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<SpanishIdentityErrorDescriber>();

        services.AddOptions<IdentityOptions>().Configure<IOptions<AuthSettings>>((options, settings) =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = settings.Value.MaxFailedAccessAttempts;
            options.Lockout.DefaultLockoutTimeSpan = settings.Value.LockoutDuration;
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedAccount = false;
        });

        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme).Configure<IOptions<AuthSettings>>((options, settings) =>
        {
            options.Cookie.Name = AuthCookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = settings.Value.CookieSecurePolicy;
            options.Cookie.SameSite = settings.Value.CookieSameSite;
            options.ExpireTimeSpan = settings.Value.SessionDuration;
            options.SlidingExpiration = true;

            // Es una API: en lugar de redirigir a una página de login se responde 401 (sin sesión) o 403 (sin permiso).
            // Se conservan los demás eventos, entre ellos la validación del security stamp que registra Identity.
            options.Events.OnRedirectToLogin = context => EscribirEstado(context.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => EscribirEstado(context.Response, StatusCodes.Status403Forbidden);
        });

        services.AddOptions<SecurityStampValidatorOptions>().Configure<IOptions<AuthSettings>>((options, settings) =>
        {
            options.ValidationInterval = settings.Value.SecurityStampValidationInterval;
            options.OnRefreshingPrincipal = SesionUsuarioFinanciero.CopiarAlRenovar;
        });

        services.AddAntiforgery();
        services.AddOptions<AntiforgeryOptions>().Configure<IOptions<AuthSettings>>((options, settings) =>
        {
            options.HeaderName = CsrfHeaderName;
            options.Cookie.Name = CsrfCookieName;
            options.Cookie.SecurePolicy = settings.Value.CookieSecurePolicy;
            options.Cookie.SameSite = settings.Value.CookieSameSite;
        });

        services.AddAuthorizationBuilder()
            // Todo endpoint sin metadatos de autorización exige sesión; los públicos se marcan con AllowAnonymous.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.AdminOnly, policy => policy.RequireAuthenticatedUser().RequireRole(Roles.Admin))
            .AddPolicy(Policies.CanManageUsers, policy => policy.RequireAuthenticatedUser().RequireRole(Roles.Admin));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(LoginRateLimitPolicy, http =>
            {
                var settings = http.RequestServices.GetRequiredService<IOptions<AuthSettings>>().Value;
                return RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = settings.LoginPermitLimit, Window = settings.LoginWindow, QueueLimit = 0 });
            });
            options.OnRejected = async (context, cancellationToken) =>
            {
                var problemDetails = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemDetails.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Demasiados intentos",
                        Detail = "Se realizaron demasiados intentos de inicio de sesión. Espere un momento e intente de nuevo.",
                        Extensions = { ["code"] = "auth.demasiados_intentos" }
                    }
                });
            };
        });

        return services;
    }

    private static Task EscribirEstado(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
