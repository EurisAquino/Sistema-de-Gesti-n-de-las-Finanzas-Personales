namespace Finanzas.Modules.Catalogos.Domain;

/// <summary>Concepto de gasto que el usuario registra en sus transacciones (ej. compra supermercado).</summary>
internal sealed class Egreso : ICatalogoConPropietario
{
    public const int DescripcionMaxLength = 150;

    private Egreso()
    {
    }

    public int Id { get; private set; }

    public int TipoEgresoId { get; private set; }

    public TipoEgreso TipoEgreso { get; private set; } = null!;

    public int RenglonEgresoId { get; private set; }

    public RenglonEgreso RenglonEgreso { get; private set; } = null!;

    public int TipoPagoDefectoId { get; private set; }

    public TipoPago TipoPagoDefecto { get; private set; } = null!;

    public string Descripcion { get; private set; } = string.Empty;

    public bool Activo { get; private set; } = true;

    public Guid? PropietarioCuentaId { get; private set; }

    public int? PropietarioUsuarioId { get; private set; }

    public Guid? CreadoPorCuentaId { get; private set; }

    public static Egreso Crear(
        int tipoEgresoId, int renglonEgresoId, int tipoPagoDefectoId, string descripcion, PropietarioCatalogo propietario, Guid? creadoPorCuentaId)
    {
        PropiedadCatalogo.ValidarAutoria(propietario, creadoPorCuentaId);

        var egreso = new Egreso
        {
            PropietarioCuentaId = propietario.CuentaId,
            PropietarioUsuarioId = propietario.UsuarioId,
            CreadoPorCuentaId = creadoPorCuentaId
        };
        egreso.Actualizar(tipoEgresoId, renglonEgresoId, tipoPagoDefectoId, descripcion);
        return egreso;
    }

    public void Actualizar(int tipoEgresoId, int renglonEgresoId, int tipoPagoDefectoId, string descripcion)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tipoEgresoId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(renglonEgresoId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tipoPagoDefectoId);
        ArgumentException.ThrowIfNullOrWhiteSpace(descripcion);

        TipoEgresoId = tipoEgresoId;
        RenglonEgresoId = renglonEgresoId;
        TipoPagoDefectoId = tipoPagoDefectoId;
        Descripcion = descripcion.Trim();
    }

    public void CambiarEstado(bool activo) => Activo = activo;
}
