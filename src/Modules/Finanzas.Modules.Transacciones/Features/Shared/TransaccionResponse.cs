using Finanzas.Modules.Catalogos.Contracts;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Domain;

namespace Finanzas.Modules.Transacciones.Features.Shared;

public sealed record TransaccionResponse(
    int Id,
    TipoTransaccion Tipo,
    int UsuarioId,
    string Usuario,
    int ConceptoId,
    string Concepto,
    int? TipoConceptoId,
    string? TipoConcepto,
    int? RenglonEgresoId,
    string? RenglonEgreso,
    int TipoPagoId,
    string TipoPago,
    DateOnly FechaTransaccion,
    DateTime FechaRegistro,
    decimal Monto,
    string? NumeroTarjeta,
    string? Comentario,
    EstadoTransaccion Estado,
    DateTime? FechaModificacion);

/// <summary>Completa las transacciones con los datos descriptivos de los módulos de usuarios y catálogos.</summary>
internal sealed class TransaccionEnriquecedor(IUsuariosApi usuarios, ICatalogosApi catalogos)
{
    private const string Desconocido = "(no disponible)";

    public async Task<IReadOnlyList<TransaccionResponse>> EnriquecerAsync(
        IReadOnlyList<Transaccion> transacciones, CancellationToken cancellationToken)
    {
        if (transacciones.Count == 0)
        {
            return [];
        }

        var usuariosPorId = await usuarios.ObtenerVariosAsync(IdsDistintos(transacciones, t => t.UsuarioId), cancellationToken);
        var egresos = await catalogos.ObtenerConceptosAsync(
            TipoTransaccion.Egreso, IdsDistintos(transacciones.Where(t => t.Tipo == TipoTransaccion.Egreso), t => t.ConceptoId), cancellationToken);
        var ingresos = await catalogos.ObtenerConceptosAsync(
            TipoTransaccion.Ingreso, IdsDistintos(transacciones.Where(t => t.Tipo == TipoTransaccion.Ingreso), t => t.ConceptoId), cancellationToken);
        var tiposPago = await catalogos.ObtenerTiposPagoAsync(IdsDistintos(transacciones, t => t.TipoPagoId), cancellationToken);

        return transacciones
            .Select(t => Mapear(
                t,
                usuariosPorId.GetValueOrDefault(t.UsuarioId)?.Nombre,
                (t.Tipo == TipoTransaccion.Egreso ? egresos : ingresos).GetValueOrDefault(t.ConceptoId),
                tiposPago.GetValueOrDefault(t.TipoPagoId)?.Descripcion))
            .ToList();
    }

    public static TransaccionResponse Mapear(Transaccion t, string? usuario, ConceptoInfo? concepto, string? tipoPago) => new(
        t.Id,
        t.Tipo,
        t.UsuarioId,
        usuario ?? Desconocido,
        t.ConceptoId,
        concepto?.Descripcion ?? Desconocido,
        concepto?.TipoConceptoId,
        concepto?.TipoConcepto,
        concepto?.RenglonEgresoId,
        concepto?.RenglonEgreso,
        t.TipoPagoId,
        tipoPago ?? Desconocido,
        t.FechaTransaccion,
        t.FechaRegistro,
        t.Monto,
        t.NumeroTarjeta,
        t.Comentario,
        t.Estado,
        t.FechaModificacion);

    private static List<int> IdsDistintos(IEnumerable<Transaccion> transacciones, Func<Transaccion, int> selector) =>
        transacciones.Select(selector).Distinct().ToList();
}
