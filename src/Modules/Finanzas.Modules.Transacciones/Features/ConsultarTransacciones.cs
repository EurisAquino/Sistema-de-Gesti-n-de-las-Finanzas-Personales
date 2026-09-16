using FluentValidation;
using Finanzas.Modules.Catalogos.Contracts;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features;

public enum OrdenTransacciones
{
    Fecha,
    Monto,
    Numero
}

/// <summary>Consulta por criterios. <see cref="TipoConceptoId"/> filtra por tipo de egreso o de ingreso según <see cref="Tipo"/>.</summary>
public sealed record ConsultarTransaccionesRequest(
    int? UsuarioId,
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
    int? TamanoPagina) : ICriteriosTransacciones;

/// <summary>Criterios comunes a la consulta administrativa y a la consulta de las transacciones propias.</summary>
internal interface ICriteriosTransacciones
{
    TipoTransaccion? Tipo { get; }

    DateOnly? Desde { get; }

    DateOnly? Hasta { get; }

    int? ConceptoId { get; }

    int? TipoConceptoId { get; }

    int? RenglonEgresoId { get; }

    decimal? MontoMinimo { get; }

    decimal? MontoMaximo { get; }

    int? Pagina { get; }

    int? TamanoPagina { get; }
}

public sealed record ConsultaTransaccionesResponse(
    IReadOnlyList<TransaccionResponse> Items,
    int Pagina,
    int TamanoPagina,
    int TotalRegistros,
    int TotalPaginas,
    decimal TotalIngresos,
    decimal TotalEgresos);

internal sealed class ConsultarTransaccionesValidator : CriteriosTransaccionesValidator<ConsultarTransaccionesRequest>;

internal abstract class CriteriosTransaccionesValidator<T> : AbstractValidator<T>
    where T : ICriteriosTransacciones
{
    public const int TamanoPaginaMaximo = 100;

    protected CriteriosTransaccionesValidator()
    {
        RuleFor(x => x.Pagina).GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual a 1.");
        RuleFor(x => x.TamanoPagina).InclusiveBetween(1, TamanoPaginaMaximo).WithMessage("El tamaño de página debe estar entre {From} y {To}.");

        RuleFor(x => x.Hasta)
            .GreaterThanOrEqualTo(x => x.Desde).WithMessage("La fecha hasta debe ser mayor o igual a la fecha desde.")
            .When(x => x.Desde.HasValue && x.Hasta.HasValue);

        RuleFor(x => x.MontoMaximo)
            .GreaterThanOrEqualTo(x => x.MontoMinimo).WithMessage("El monto máximo debe ser mayor o igual al monto mínimo.")
            .When(x => x.MontoMinimo.HasValue && x.MontoMaximo.HasValue);

        RuleFor(x => x.Tipo)
            .NotNull().WithMessage("Indique el tipo de transacción para filtrar por concepto o tipo de concepto.")
            .When(x => x.ConceptoId.HasValue || x.TipoConceptoId.HasValue);

        RuleFor(x => x.Tipo)
            .Must(tipo => tipo is null or TipoTransaccion.Egreso).WithMessage("El renglón solo aplica a egresos.")
            .When(x => x.RenglonEgresoId.HasValue);
    }
}

internal sealed class ConsultarTransaccionesHandler(
    TransaccionesDbContext db,
    ICatalogosApi catalogos,
    TransaccionEnriquecedor enriquecedor) : IHandler
{
    private const int TamanoPaginaPorDefecto = 20;

    public async Task<ConsultaTransaccionesResponse> HandleAsync(ConsultarTransaccionesRequest request, CancellationToken cancellationToken)
    {
        var query = await FiltrarAsync(request, cancellationToken);

        var pagina = request.Pagina ?? 1;
        var tamanoPagina = request.TamanoPagina ?? TamanoPaginaPorDefecto;

        var totalRegistros = await query.CountAsync(cancellationToken);
        var totales = await query.CalcularTotalesAsync(cancellationToken);

        var transacciones = await Ordenar(query, request.OrdenarPor ?? OrdenTransacciones.Fecha, request.Descendente ?? true)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        return new ConsultaTransaccionesResponse(
            await enriquecedor.EnriquecerAsync(transacciones, cancellationToken),
            pagina,
            tamanoPagina,
            totalRegistros,
            (int)Math.Ceiling(totalRegistros / (double)tamanoPagina),
            totales.TotalIngresos,
            totales.TotalEgresos);
    }

    private async Task<IQueryable<Transaccion>> FiltrarAsync(ConsultarTransaccionesRequest request, CancellationToken cancellationToken)
    {
        var query = db.Transacciones.AsNoTracking();

        if (request.UsuarioId is { } usuarioId)
        {
            query = query.Where(t => t.UsuarioId == usuarioId);
        }

        var tipo = request.RenglonEgresoId.HasValue ? TipoTransaccion.Egreso : request.Tipo;
        if (tipo is { } tipoTransaccion)
        {
            query = query.Where(t => t.Tipo == tipoTransaccion);
        }

        if (request.Desde is { } desde)
        {
            query = query.Where(t => t.FechaTransaccion >= desde);
        }

        if (request.Hasta is { } hasta)
        {
            query = query.Where(t => t.FechaTransaccion <= hasta);
        }

        if (request.ConceptoId is { } conceptoId)
        {
            query = query.Where(t => t.ConceptoId == conceptoId);
        }

        if (tipo is { } tipoConcepto && (request.TipoConceptoId.HasValue || request.RenglonEgresoId.HasValue))
        {
            var conceptoIds = await catalogos.BuscarConceptoIdsAsync(tipoConcepto, request.TipoConceptoId, request.RenglonEgresoId, cancellationToken);
            query = query.Where(t => conceptoIds.Contains(t.ConceptoId));
        }

        if (request.TipoPagoId is { } tipoPagoId)
        {
            query = query.Where(t => t.TipoPagoId == tipoPagoId);
        }

        if (request.Estado is { } estado)
        {
            query = query.Where(t => t.Estado == estado);
        }

        if (request.MontoMinimo is { } montoMinimo)
        {
            query = query.Where(t => t.Monto >= montoMinimo);
        }

        if (request.MontoMaximo is { } montoMaximo)
        {
            query = query.Where(t => t.Monto <= montoMaximo);
        }

        if (!string.IsNullOrWhiteSpace(request.Buscar))
        {
            var texto = request.Buscar.Trim();
            query = query.Where(t => t.Comentario != null && t.Comentario.Contains(texto));
        }

        return query;
    }

    private static IQueryable<Transaccion> Ordenar(IQueryable<Transaccion> query, OrdenTransacciones orden, bool descendente) =>
        (orden, descendente) switch
        {
            (OrdenTransacciones.Monto, true) => query.OrderByDescending(t => t.Monto).ThenByDescending(t => t.Id),
            (OrdenTransacciones.Monto, false) => query.OrderBy(t => t.Monto).ThenBy(t => t.Id),
            (OrdenTransacciones.Numero, true) => query.OrderByDescending(t => t.Id),
            (OrdenTransacciones.Numero, false) => query.OrderBy(t => t.Id),
            (_, true) => query.OrderByDescending(t => t.FechaTransaccion).ThenByDescending(t => t.Id),
            (_, false) => query.OrderBy(t => t.FechaTransaccion).ThenBy(t => t.Id)
        };
}

internal static class ConsultarTransaccionesEndpoint
{
    public static void MapConsultarTransacciones(this IEndpointRouteBuilder transacciones) =>
        transacciones.MapGet("/", async ([AsParameters] ConsultarTransaccionesRequest request, ConsultarTransaccionesHandler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(request, ct)))
            .WithRequestValidation<ConsultarTransaccionesRequest>();
}
