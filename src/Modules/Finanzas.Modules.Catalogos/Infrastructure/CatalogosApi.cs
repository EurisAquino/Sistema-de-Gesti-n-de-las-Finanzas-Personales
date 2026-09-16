using Finanzas.Modules.Catalogos.Contracts;
using Finanzas.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Catalogos.Infrastructure;

internal sealed class CatalogosApi(CatalogosDbContext db) : ICatalogosApi
{
    public async Task<ConceptoInfo?> ObtenerConceptoAsync(TipoTransaccion tipo, int id, CancellationToken cancellationToken)
    {
        var conceptos = await ObtenerConceptosAsync(tipo, [id], cancellationToken);
        return conceptos.GetValueOrDefault(id);
    }

    public async Task<IReadOnlyDictionary<int, ConceptoInfo>> ObtenerConceptosAsync(
        TipoTransaccion tipo, IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<int, ConceptoInfo>();
        }

        var conceptos = tipo == TipoTransaccion.Egreso
            ? await db.Egresos.AsNoTracking()
                .Where(e => ids.Contains(e.Id))
                .Select(e => new ConceptoInfo(
                    e.Id, TipoTransaccion.Egreso, e.Descripcion, e.Activo,
                    e.TipoEgresoId, e.TipoEgreso.Descripcion,
                    e.RenglonEgresoId, e.RenglonEgreso.Descripcion,
                    e.TipoPagoDefectoId, null, e.PropietarioCuentaId, e.PropietarioUsuarioId))
                .ToListAsync(cancellationToken)
            : await db.Ingresos.AsNoTracking()
                .Where(i => ids.Contains(i.Id))
                .Select(i => new ConceptoInfo(
                    i.Id, TipoTransaccion.Ingreso, i.Descripcion, i.Activo,
                    i.TipoIngresoId, i.TipoIngreso.Descripcion,
                    null, null, null, i.Institucion, i.PropietarioCuentaId, i.PropietarioUsuarioId))
                .ToListAsync(cancellationToken);

        return conceptos.ToDictionary(c => c.Id);
    }

    public async Task<TipoPagoInfo?> ObtenerTipoPagoAsync(int id, CancellationToken cancellationToken)
    {
        var tipos = await ObtenerTiposPagoAsync([id], cancellationToken);
        return tipos.GetValueOrDefault(id);
    }

    public async Task<IReadOnlyDictionary<int, TipoPagoInfo>> ObtenerTiposPagoAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<int, TipoPagoInfo>();
        }

        return await db.TiposPago.AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .Select(t => new TipoPagoInfo(t.Id, t.Descripcion, t.Activo, t.PropietarioCuentaId, t.PropietarioUsuarioId))
            .ToDictionaryAsync(t => t.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<int>> BuscarConceptoIdsAsync(
        TipoTransaccion tipo, int? tipoConceptoId, int? renglonEgresoId, CancellationToken cancellationToken)
    {
        if (tipo == TipoTransaccion.Ingreso)
        {
            var ingresos = db.Ingresos.AsNoTracking();
            if (tipoConceptoId is { } tipoIngresoId)
            {
                ingresos = ingresos.Where(i => i.TipoIngresoId == tipoIngresoId);
            }

            return await ingresos.Select(i => i.Id).ToListAsync(cancellationToken);
        }

        var egresos = db.Egresos.AsNoTracking();
        if (tipoConceptoId is { } tipoEgresoId)
        {
            egresos = egresos.Where(e => e.TipoEgresoId == tipoEgresoId);
        }

        if (renglonEgresoId is { } renglonId)
        {
            egresos = egresos.Where(e => e.RenglonEgresoId == renglonId);
        }

        return await egresos.Select(e => e.Id).ToListAsync(cancellationToken);
    }
}
