using System.Text.Json.Serialization;
using Finanzas.Api.Infrastructure;
using Finanzas.Modules.Catalogos;
using Finanzas.Modules.Cortes;
using Finanzas.Modules.Identidad;
using Finanzas.Modules.Transacciones;
using Finanzas.Modules.Usuarios;
using Finanzas.SharedKernel.Security;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Solo los orígenes configurados; AllowCredentials permite enviar la cookie de sesión (nunca junto con AllowAnyOrigin).
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

// Módulos del monolito. El orden define también el orden de aplicación de migraciones.
builder.Services
    .AddIdentidadModule()
    .AddCatalogosModule()
    .AddUsuariosModule()
    .AddTransaccionesModule()
    .AddCortesModule();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsProduction())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AntiforgeryValidationMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference(options => options.WithTitle("Finanzas Personales API")).AllowAnonymous();
}

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.MigrateModuleDatabasesAsync();
}

await app.Services.SeedIdentidadAsync(app.Lifetime.ApplicationStopping);

app.MapIdentidadModule();

// Autoservicio: cada cuenta opera solo sobre el usuario financiero vinculado a ella (transacciones y cortes propios).
app.MapUsuariosMiCuenta();
app.MapTransaccionesMiCuenta();
app.MapCortesMiCuenta();

// Catálogos: cualquier cuenta autenticada; el módulo aplica la propiedad (globales, personales y acceso total del administrador).
app.MapCatalogosModule();

// La gestión financiera de todos los usuarios (registros, cortes, usuarios financieros) es exclusiva de administradores.
var finanzas = app.MapGroup(string.Empty).RequireAuthorization(Policies.AdminOnly);
finanzas.MapUsuariosModule();
finanzas.MapTransaccionesModule();
finanzas.MapCortesModule();

app.MapHealthChecks("/health").AllowAnonymous();

await app.RunAsync();
