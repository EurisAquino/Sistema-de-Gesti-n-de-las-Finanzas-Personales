using FluentValidation;
using Finanzas.Modules.Cortes.Domain;
using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Cortes.Infrastructure;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Cortes.Features;

public sealed record ProcesarLoteCortesRequest(int Anio, int Mes);

public sealed record CorteOmitido(int UsuarioId, string Usuario, string Motivo);

public sealed record ProcesarLoteCortesResponse(
    int Anio,
    int Mes,
    IReadOnlyList<CorteResponse> Procesados,
    IReadOnlyList<CorteOmitido> Omitidos);

internal sealed class ProcesarLoteCortesValidator : AbstractValidator<ProcesarLoteCortesRequest>
{
    public ProcesarLoteCortesValidator()
    {
        RuleFor(x => x.Anio).InclusiveBetween(CortesReglas.AnioMinimo, CortesReglas.AnioMaximo).WithMessage("El año debe estar entre {From} y {To}.");
        RuleFor(x => x.Mes).InclusiveBetween(1, 12).WithMessage("El mes debe estar entre 1 y 12.");
    }
}

/// <summary>Proceso de corte mensual para todos los usuarios activos. Los usuarios que no cumplen las reglas se omiten con su motivo.</summary>
internal sealed class ProcesarLoteCortesHandler(CortesDbContext db, IUsuariosApi usuarios, CalculadoraCorte calculadora, ICurrentUser currentUser) : IHandler
{
    public async Task<ProcesarLoteCortesResponse> HandleAsync(ProcesarLoteCortesRequest request, CancellationToken cancellationToken)
    {
        var procesados = new List<(UsuarioInfo Usuario, CorteMensual Corte)>();
        var omitidos = new List<CorteOmitido>();

        foreach (var usuario in await usuarios.ListarActivosAsync(cancellationToken))
        {
            var calculo = await calculadora.CalcularAsync(usuario, request.Anio, request.Mes, cancellationToken);
            if (calculo.IsSuccess)
            {
                db.Cortes.Add(calculo.Value);
                procesados.Add((usuario, calculo.Value));
            }
            else
            {
                omitidos.Add(new CorteOmitido(usuario.Id, usuario.Nombre, calculo.Error.Message));
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        return new ProcesarLoteCortesResponse(
            request.Anio,
            request.Mes,
            procesados.Select(p => p.Corte.ToResponse(p.Usuario.Nombre, currentUser.UserName)).ToList(),
            omitidos);
    }
}

internal static class ProcesarLoteCortesEndpoint
{
    public static void MapProcesarLoteCortes(this IEndpointRouteBuilder cortes) =>
        cortes.MapPost("/lote", async (ProcesarLoteCortesRequest request, ProcesarLoteCortesHandler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(request, ct)))
            .WithRequestValidation<ProcesarLoteCortesRequest>();
}
