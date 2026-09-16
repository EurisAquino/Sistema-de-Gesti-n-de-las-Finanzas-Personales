using System.Text.Json.Serialization;
using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Cortes.Infrastructure;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Cortes.Features;

/// <summary>Filtro por fecha de corte. No incluye UsuarioId: se usa el usuario financiero vinculado a la sesión.</summary>
public sealed record MisCortesRequest(DateOnly? Desde, DateOnly? Hasta) : IRangoFechaCorte;

/// <summary>Período del corte propio. No acepta UsuarioId: un campo adicional hace fallar la solicitud.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MiPeriodoCorteRequest(int Anio, int Mes) : IPeriodoCorte
{
    internal PeriodoCorteRequest ParaUsuario(int usuarioId) => new(usuarioId, Anio, Mes);
}

internal sealed class MisCortesValidator : RangoFechaCorteValidator<MisCortesRequest>;

internal sealed class MiPeriodoCorteValidator : PeriodoCorteValidator<MiPeriodoCorteRequest>;

/// <summary>
/// Cortes del usuario financiero de la sesión: consultar, simular, procesar y revertir el último.
/// Cada corte es individual, así que procesarlo o revertirlo no afecta los cortes ni los períodos de otros usuarios.
/// Delega en los casos de uso administrativos, que aplican las mismas reglas (período finalizado, orden, sin duplicados).
/// </summary>
internal sealed class MisCortesHandler(
    IUsuariosApi usuarios,
    CortesDbContext db,
    ReporteCortesHandler reporte,
    SimularCorteHandler simular,
    ProcesarCorteHandler procesar,
    RevertirCorteHandler revertir) : IHandler
{
    public async Task<Result<ReporteCortesResponse>> ReporteAsync(MisCortesRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        return usuario.IsSuccess
            ? await reporte.GenerarAsync(new ReporteCortesRequest(usuario.Value.Id, request.Desde, request.Hasta), cancellationToken)
            : usuario.Error;
    }

    public async Task<Result<CorteResponse>> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        if (!usuario.IsSuccess)
        {
            return usuario.Error;
        }

        return await EsPropioAsync(id, usuario.Value, cancellationToken)
            ? await reporte.ObtenerAsync(id, cancellationToken)
            : CortesErrors.NoEncontrado(id);
    }

    public async Task<Result<ProximoCorteResponse>> ProximoAsync(CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        return usuario.IsSuccess ? await simular.ProximoAsync(usuario.Value.Id, cancellationToken) : usuario.Error;
    }

    public async Task<Result<CorteResponse>> SimularAsync(MiPeriodoCorteRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        return usuario.IsSuccess ? await simular.SimularAsync(request.ParaUsuario(usuario.Value.Id), cancellationToken) : usuario.Error;
    }

    public async Task<Result<CorteResponse>> ProcesarAsync(MiPeriodoCorteRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        return usuario.IsSuccess ? await procesar.HandleAsync(request.ParaUsuario(usuario.Value.Id), cancellationToken) : usuario.Error;
    }

    public async Task<Result> RevertirAsync(int id, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        if (!usuario.IsSuccess)
        {
            return usuario.Error;
        }

        return await EsPropioAsync(id, usuario.Value, cancellationToken)
            ? await revertir.HandleAsync(id, cancellationToken)
            : CortesErrors.NoEncontrado(id);
    }

    /// <summary>Un corte ajeno (de otro usuario, aunque comparta la cuenta) responde igual que uno inexistente.</summary>
    private Task<bool> EsPropioAsync(int id, UsuarioInfo usuario, CancellationToken cancellationToken) =>
        db.Cortes.AnyAsync(c => c.Id == id && c.UsuarioId == usuario.Id, cancellationToken);
}

internal static class MisCortesEndpoints
{
    public static void MapMisCortes(this IEndpointRouteBuilder mios)
    {
        mios.MapGet("/", async ([AsParameters] MisCortesRequest request, MisCortesHandler handler, CancellationToken ct) =>
                (await handler.ReporteAsync(request, ct)).ToOk())
            .WithRequestValidation<MisCortesRequest>();

        mios.MapGet("/proximo", async (MisCortesHandler handler, CancellationToken ct) =>
            (await handler.ProximoAsync(ct)).ToOk());

        mios.MapGet("/simulacion", async ([AsParameters] MiPeriodoCorteRequest request, MisCortesHandler handler, CancellationToken ct) =>
                (await handler.SimularAsync(request, ct)).ToOk())
            .WithRequestValidation<MiPeriodoCorteRequest>();

        mios.MapGet("/{id:int}", async (int id, MisCortesHandler handler, CancellationToken ct) =>
                (await handler.ObtenerAsync(id, ct)).ToOk())
            .ProducesProblem(StatusCodes.Status404NotFound);

        mios.MapPost("/", async (MiPeriodoCorteRequest request, HttpContext http, MisCortesHandler handler, CancellationToken ct) =>
                (await handler.ProcesarAsync(request, ct)).ToCreated(http, c => c.Id))
            .WithRequestValidation<MiPeriodoCorteRequest>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        mios.MapDelete("/{id:int}", async (int id, MisCortesHandler handler, CancellationToken ct) =>
                (await handler.RevertirAsync(id, ct)).ToNoContent())
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
