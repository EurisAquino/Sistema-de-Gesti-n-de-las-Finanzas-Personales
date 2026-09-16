namespace Finanzas.Modules.Catalogos.Domain;

/// <summary>Concepto de ingreso asociado a una institución, empleador o cliente (ej. salario base UNAPEC).</summary>
internal sealed class Ingreso : ICatalogoConPropietario
{
    public const int DescripcionMaxLength = 150;
    public const int InstitucionMaxLength = 150;

    private Ingreso()
    {
    }

    public int Id { get; private set; }

    public int TipoIngresoId { get; private set; }

    public TipoIngreso TipoIngreso { get; private set; } = null!;

    public string Descripcion { get; private set; } = string.Empty;

    public string Institucion { get; private set; } = string.Empty;

    public bool Activo { get; private set; } = true;

    public Guid? PropietarioCuentaId { get; private set; }

    public int? PropietarioUsuarioId { get; private set; }

    public Guid? CreadoPorCuentaId { get; private set; }

    public static Ingreso Crear(int tipoIngresoId, string descripcion, string institucion, PropietarioCatalogo propietario, Guid? creadoPorCuentaId)
    {
        PropiedadCatalogo.ValidarAutoria(propietario, creadoPorCuentaId);

        var ingreso = new Ingreso
        {
            PropietarioCuentaId = propietario.CuentaId,
            PropietarioUsuarioId = propietario.UsuarioId,
            CreadoPorCuentaId = creadoPorCuentaId
        };
        ingreso.Actualizar(tipoIngresoId, descripcion, institucion);
        return ingreso;
    }

    public void Actualizar(int tipoIngresoId, string descripcion, string institucion)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tipoIngresoId);
        ArgumentException.ThrowIfNullOrWhiteSpace(descripcion);
        ArgumentException.ThrowIfNullOrWhiteSpace(institucion);

        TipoIngresoId = tipoIngresoId;
        Descripcion = descripcion.Trim();
        Institucion = institucion.Trim();
    }

    public void CambiarEstado(bool activo) => Activo = activo;
}
