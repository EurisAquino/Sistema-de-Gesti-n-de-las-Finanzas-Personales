using Finanzas.SharedKernel.Domain;

namespace Finanzas.Modules.Catalogos.Contracts;

/// <summary>
/// Concepto de una transacción: un egreso o un ingreso del catálogo.
/// <see cref="TipoConceptoId"/> es el tipo de egreso o de ingreso según <see cref="Tipo"/>.
/// </summary>
/// <param name="PropietarioCuentaId"><c>null</c> si es un catálogo global; en otro caso, la cuenta titular del dueño.</param>
/// <param name="PropietarioUsuarioId">Usuario financiero dueño del concepto personal.</param>
public sealed record ConceptoInfo(
    int Id,
    TipoTransaccion Tipo,
    string Descripcion,
    bool Activo,
    int TipoConceptoId,
    string TipoConcepto,
    int? RenglonEgresoId,
    string? RenglonEgreso,
    int? TipoPagoDefectoId,
    string? Institucion,
    Guid? PropietarioCuentaId,
    int? PropietarioUsuarioId)
{
    /// <summary>Un concepto global lo usa cualquiera; uno personal, solo su usuario financiero (no los demás de su cuenta).</summary>
    public bool EsVisiblePara(int usuarioId) => PropietarioCuentaId is null || PropietarioUsuarioId == usuarioId;
}

public sealed record TipoPagoInfo(int Id, string Descripcion, bool Activo, Guid? PropietarioCuentaId, int? PropietarioUsuarioId)
{
    public bool EsVisiblePara(int usuarioId) => PropietarioCuentaId is null || PropietarioUsuarioId == usuarioId;
}

/// <summary>API pública del módulo de catálogos para el resto de los módulos.</summary>
public interface ICatalogosApi
{
    Task<ConceptoInfo?> ObtenerConceptoAsync(TipoTransaccion tipo, int id, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, ConceptoInfo>> ObtenerConceptosAsync(
        TipoTransaccion tipo, IReadOnlyCollection<int> ids, CancellationToken cancellationToken);

    Task<TipoPagoInfo?> ObtenerTipoPagoAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, TipoPagoInfo>> ObtenerTiposPagoAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);

    Task<IReadOnlyList<int>> BuscarConceptoIdsAsync(
        TipoTransaccion tipo, int? tipoConceptoId, int? renglonEgresoId, CancellationToken cancellationToken);
}
