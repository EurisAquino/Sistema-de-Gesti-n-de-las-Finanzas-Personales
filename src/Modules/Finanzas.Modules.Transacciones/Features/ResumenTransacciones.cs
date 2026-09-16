using FluentValidation;
using Finanzas.Modules.Catalogos.Contracts;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Time;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features;

public sealed record ResumenTransaccionesRequest(int? UsuarioId, DateOnly? Desde, DateOnly? Hasta) : IRangoFechas;

internal interface IRangoFechas
{
    DateOnly? Desde { get; }

    DateOnly? Hasta { get; }
}

public sealed record ResumenMensual(int Anio, int Mes, decimal Ingresos, decimal Egresos);

public sealed record ResumenCategoria(int Id, string Descripcion, decimal Total);

public sealed record ResumenTransaccionesResponse(
    DateOnly Desde,
    DateOnly Hasta,
    decimal TotalIngresos,
    decimal TotalEgresos,
    decimal Balance,
    int CantidadTransacciones,
    IReadOnlyList<ResumenMensual> PorMes,
    IReadOnlyList<ResumenCategoria> EgresosPorRenglon,
    IReadOnlyList<ResumenCategoria> IngresosPorTipo);

internal sealed class ResumenTransaccionesValidator : RangoFechasValidator<ResumenTransaccionesRequest>;

internal abstract class RangoFechasValidator<T> : AbstractValidator<T>
    where T : IRangoFechas
{
    protected RangoFechasValidator() =>
        RuleFor(x => x.Hasta)
            .GreaterThanOrEqualTo(x => x.Desde).WithMessage("La fecha hasta debe ser mayor o igual a la fecha desde.")
            .When(x => x.Desde.HasValue && x.Hasta.HasValue);
}

/// <summary>Indicadores para el tablero: totales, evolución mensual y distribución por categoría.</summary>
internal sealed class ResumenTransaccionesHandler(TransaccionesDbContext db, ICatalogosApi catalogos, TimeProvider clock) : IHandler
{
    private const int MesesPorDefecto = 6;

    public async Task<ResumenTransaccionesResponse> HandleAsync(ResumenTransaccionesRequest request, CancellationToken cancellationToken)
    {
        var hasta = request.Hasta ?? clock.Hoy();
        var desde = request.Desde ?? new DateOnly(hasta.Year, hasta.Month, 1).AddMonths(1 - MesesPorDefecto);

        var query = db.Transacciones.AsNoTracking()
            .Where(t => t.Estado == EstadoTransaccion.Activa && t.FechaTransaccion >= desde && t.FechaTransaccion <= hasta);

        if (request.UsuarioId is { } usuarioId)
        {
            query = query.Where(t => t.UsuarioId == usuarioId);
        }

        // Se agrega en la base de datos por día y concepto; la agrupación por mes y categoría se hace en memoria.
        var filas = await query
            .GroupBy(t => new { t.FechaTransaccion, t.Tipo, t.ConceptoId })
            .Select(g => new FilaResumen(g.Key.FechaTransaccion, g.Key.Tipo, g.Key.ConceptoId, g.Sum(t => t.Monto), g.Count()))
            .ToListAsync(cancellationToken);

        var totalIngresos = filas.Where(f => f.Tipo == TipoTransaccion.Ingreso).Sum(f => f.Total);
        var totalEgresos = filas.Where(f => f.Tipo == TipoTransaccion.Egreso).Sum(f => f.Total);

        return new ResumenTransaccionesResponse(
            desde,
            hasta,
            totalIngresos,
            totalEgresos,
            totalIngresos - totalEgresos,
            filas.Sum(f => f.Cantidad),
            AgruparPorMes(filas, desde, hasta),
            await AgruparPorCategoriaAsync(filas, TipoTransaccion.Egreso, c => (c.RenglonEgresoId ?? 0, c.RenglonEgreso ?? "Sin renglón"), cancellationToken),
            await AgruparPorCategoriaAsync(filas, TipoTransaccion.Ingreso, c => (c.TipoConceptoId, c.TipoConcepto), cancellationToken));
    }

    private static List<ResumenMensual> AgruparPorMes(IReadOnlyList<FilaResumen> filas, DateOnly desde, DateOnly hasta)
    {
        var meses = new List<ResumenMensual>();
        for (var mes = new DateOnly(desde.Year, desde.Month, 1); mes <= hasta; mes = mes.AddMonths(1))
        {
            var delMes = filas.Where(f => f.Fecha.Year == mes.Year && f.Fecha.Month == mes.Month).ToList();
            meses.Add(new ResumenMensual(
                mes.Year,
                mes.Month,
                delMes.Where(f => f.Tipo == TipoTransaccion.Ingreso).Sum(f => f.Total),
                delMes.Where(f => f.Tipo == TipoTransaccion.Egreso).Sum(f => f.Total)));
        }

        return meses;
    }

    private async Task<List<ResumenCategoria>> AgruparPorCategoriaAsync(
        IReadOnlyList<FilaResumen> filas,
        TipoTransaccion tipo,
        Func<ConceptoInfo, (int Id, string Descripcion)> categoria,
        CancellationToken cancellationToken)
    {
        var delTipo = filas.Where(f => f.Tipo == tipo).ToList();
        var conceptos = await catalogos.ObtenerConceptosAsync(tipo, delTipo.Select(f => f.ConceptoId).Distinct().ToList(), cancellationToken);

        return delTipo
            .GroupBy(f => conceptos.TryGetValue(f.ConceptoId, out var concepto) ? categoria(concepto) : (0, "Sin clasificar"))
            .Select(g => new ResumenCategoria(g.Key.Item1, g.Key.Item2, g.Sum(f => f.Total)))
            .OrderByDescending(c => c.Total)
            .ToList();
    }

    private sealed record FilaResumen(DateOnly Fecha, TipoTransaccion Tipo, int ConceptoId, decimal Total, int Cantidad);
}

internal static class ResumenTransaccionesEndpoint
{
    public static void MapResumenTransacciones(this IEndpointRouteBuilder transacciones) =>
        transacciones.MapGet("/resumen", async ([AsParameters] ResumenTransaccionesRequest request, ResumenTransaccionesHandler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(request, ct)))
            .WithRequestValidation<ResumenTransaccionesRequest>();
}
