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

namespace Finanzas.Modules.Cortes.Features;

/// <summary>Procesa el corte de un único usuario financiero: no afecta los cortes ni los períodos de los demás.</summary>
internal sealed class ProcesarCorteHandler(CortesDbContext db, IUsuariosApi usuarios, CalculadoraCorte calculadora, ICurrentUser currentUser) : IHandler
{
    public async Task<Result<CorteResponse>> HandleAsync(PeriodoCorteRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerAsync(request.UsuarioId, cancellationToken);
        if (usuario is null)
        {
            return CortesErrors.UsuarioNoEncontrado(request.UsuarioId);
        }

        var calculo = await calculadora.CalcularAsync(usuario, request.Anio, request.Mes, cancellationToken);
        if (!calculo.IsSuccess)
        {
            return calculo.Error;
        }

        db.Cortes.Add(calculo.Value);
        await db.SaveChangesAsync(cancellationToken);

        return calculo.Value.ToResponse(usuario.Nombre, currentUser.UserName);
    }
}

internal static class ProcesarCorteEndpoint
{
    public static void MapProcesarCorte(this IEndpointRouteBuilder cortes) =>
        cortes.MapPost("/", async (PeriodoCorteRequest request, HttpContext http, ProcesarCorteHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreated(http, r => r.Id))
            .WithRequestValidation<PeriodoCorteRequest>();
}
