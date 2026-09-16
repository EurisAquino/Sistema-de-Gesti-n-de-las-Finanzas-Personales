using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Time;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features;

/// <summary>Mismos criterios que la consulta administrativa, pero sin UsuarioId: el usuario sale de la sesión.</summary>
public sealed record MisTransaccionesRequest(
    TipoTransaccion? Tipo,
    DateOnly? Desde,
    DateOnly? Hasta,
    int? ConceptoId,
    int? TipoConceptoId,
    int? RenglonEgresoId,
    int? TipoPagoId,
    EstadoTransaccion? Estado,
    decimal? MontoMinimo,
    decimal? MontoMaximo,
    string? Buscar,
    OrdenTransacciones? OrdenarPor,
    bool? Descendente,
    int? Pagina,
    int? TamanoPagina) : ICriteriosTransacciones
{
    internal ConsultarTransaccionesRequest ParaUsuario(int usuarioId) => new(
        usuarioId, Tipo, Desde, Hasta, ConceptoId, TipoConceptoId, RenglonEgresoId, TipoPagoId,
        Estado, MontoMinimo, MontoMaximo, Buscar, OrdenarPor, Descendente, Pagina, TamanoPagina);
}

public sealed record MiResumenRequest(DateOnly? Desde, DateOnly? Hasta) : IRangoFechas;

public sealed record MiLimiteEgresosRequest(DateOnly? Fecha);

internal sealed class MisTransaccionesValidator : CriteriosTransaccionesValidator<MisTransaccionesRequest>;

internal sealed class MiResumenValidator : RangoFechasValidator<MiResumenRequest>;

/// <summary>
/// Consulta de las transacciones de la sesión. El usuario financiero se obtiene de la identidad
/// (ICurrentUser → cuenta → usuario vinculado elegido en la sesión); nunca de un identificador enviado por el cliente.
/// </summary>
internal sealed class MisTransaccionesHandler(
    IUsuariosApi usuarios,
    TransaccionesDbContext db,
    TransaccionEnriquecedor enriquecedor,
    ConsultarTransaccionesHandler consultar,
    ResumenTransaccionesHandler resumen,
    LimiteEgresosService limites,
    TimeProvider clock) : IHandler
{
    public async Task<Result<ConsultaTransaccionesResponse>> ListarAsync(MisTransaccionesRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        return usuario.IsSuccess
            ? await consultar.HandleAsync(request.ParaUsuario(usuario.Value.Id), cancellationToken)
            : usuario.Error;
    }

    public async Task<Result<TransaccionResponse>> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        if (!usuario.IsSuccess)
        {
            return usuario.Error;
        }

        // La propiedad forma parte de la consulta: una transacción ajena responde igual que una inexistente (404).
        var transaccion = await db.Transacciones.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id && t.UsuarioId == usuario.Value.Id, cancellationToken);

        return transaccion is null
            ? TransaccionesErrors.NoEncontrada(id)
            : (await enriquecedor.EnriquecerAsync([transaccion], cancellationToken))[0];
    }

    public async Task<Result<ResumenTransaccionesResponse>> ResumenAsync(MiResumenRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        return usuario.IsSuccess
            ? await resumen.HandleAsync(new ResumenTransaccionesRequest(usuario.Value.Id, request.Desde, request.Hasta), cancellationToken)
            : usuario.Error;
    }

    public async Task<Result<EstadoLimiteEgresos>> LimiteAsync(MiLimiteEgresosRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        return usuario.IsSuccess
            ? await limites.EvaluarAsync(usuario.Value, request.Fecha ?? clock.Hoy(), cancellationToken)
            : usuario.Error;
    }
}

internal static class MisTransaccionesEndpoints
{
    public static void MapMisTransacciones(this IEndpointRouteBuilder mias)
    {
        mias.MapGet("/", async ([AsParameters] MisTransaccionesRequest request, MisTransaccionesHandler handler, CancellationToken ct) =>
                (await handler.ListarAsync(request, ct)).ToOk())
            .WithRequestValidation<MisTransaccionesRequest>();

        mias.MapGet("/resumen", async ([AsParameters] MiResumenRequest request, MisTransaccionesHandler handler, CancellationToken ct) =>
                (await handler.ResumenAsync(request, ct)).ToOk())
            .WithRequestValidation<MiResumenRequest>();

        mias.MapGet("/limite-egresos", async ([AsParameters] MiLimiteEgresosRequest request, MisTransaccionesHandler handler, CancellationToken ct) =>
            (await handler.LimiteAsync(request, ct)).ToOk());

        mias.MapGet("/{id:int}", async (int id, MisTransaccionesHandler handler, CancellationToken ct) =>
                (await handler.ObtenerAsync(id, ct)).ToOk())
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
