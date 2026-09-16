using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Time;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Cortes.Features;

public sealed record ProximoCorteResponse(int UsuarioId, int Anio, int Mes, DateOnly FechaDesde, DateOnly FechaCorte, bool Disponible);

/// <summary>Calcula un corte sin guardarlo, para revisar los montos antes de procesarlo.</summary>
internal sealed class SimularCorteHandler(IUsuariosApi usuarios, CalculadoraCorte calculadora, TimeProvider clock) : IHandler
{
    public async Task<Result<CorteResponse>> SimularAsync(PeriodoCorteRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerAsync(request.UsuarioId, cancellationToken);
        if (usuario is null)
        {
            return CortesErrors.UsuarioNoEncontrado(request.UsuarioId);
        }

        var calculo = await calculadora.CalcularAsync(usuario, request.Anio, request.Mes, cancellationToken);
        return calculo.IsSuccess ? calculo.Value.ToResponse(usuario.Nombre, procesadoPor: null) : calculo.Error;
    }

    public async Task<Result<ProximoCorteResponse>> ProximoAsync(int usuarioId, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerAsync(usuarioId, cancellationToken);
        if (usuario is null)
        {
            return CortesErrors.UsuarioNoEncontrado(usuarioId);
        }

        var periodo = await calculadora.ProximoPeriodoAsync(usuario, cancellationToken);
        return new ProximoCorteResponse(
            usuario.Id,
            periodo.Anio,
            periodo.Mes,
            periodo.Desde,
            periodo.Hasta,
            Disponible: periodo.Hasta <= clock.Hoy());
    }
}

internal static class SimularCorteEndpoints
{
    public static void MapSimularCorte(this IEndpointRouteBuilder cortes)
    {
        cortes.MapGet("/simulacion", async ([AsParameters] PeriodoCorteRequest request, SimularCorteHandler handler, CancellationToken ct) =>
                (await handler.SimularAsync(request, ct)).ToOk())
            .WithRequestValidation<PeriodoCorteRequest>();

        cortes.MapGet("/proximo", async (int usuarioId, SimularCorteHandler handler, CancellationToken ct) =>
            (await handler.ProximoAsync(usuarioId, ct)).ToOk());
    }
}
