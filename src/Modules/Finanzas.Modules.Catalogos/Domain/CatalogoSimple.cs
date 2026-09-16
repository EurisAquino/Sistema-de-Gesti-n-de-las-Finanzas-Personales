namespace Finanzas.Modules.Catalogos.Domain;

/// <summary>Catálogo básico formado por una descripción, un estado y su propietario.</summary>
internal abstract class CatalogoSimple : ICatalogoConPropietario
{
    public const int DescripcionMaxLength = 100;

    public int Id { get; private set; }

    public string Descripcion { get; private set; } = string.Empty;

    public bool Activo { get; private set; } = true;

    public Guid? PropietarioCuentaId { get; private set; }

    public int? PropietarioUsuarioId { get; private set; }

    public Guid? CreadoPorCuentaId { get; private set; }

    public void Actualizar(string descripcion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(descripcion);
        Descripcion = descripcion.Trim();
    }

    public void CambiarEstado(bool activo) => Activo = activo;

    /// <summary>La autoría se asigna al crear el registro y no cambia después.</summary>
    protected void AsignarAutoria(PropietarioCatalogo propietario, Guid? creadoPorCuentaId)
    {
        PropiedadCatalogo.ValidarAutoria(propietario, creadoPorCuentaId);
        PropietarioCuentaId = propietario.CuentaId;
        PropietarioUsuarioId = propietario.UsuarioId;
        CreadoPorCuentaId = creadoPorCuentaId;
    }
}

/// <summary>Permite a los slices genéricos crear instancias y describir el catálogo concreto.</summary>
internal interface ICatalogoSimple<TSelf>
    where TSelf : CatalogoSimple, ICatalogoSimple<TSelf>
{
    static abstract string NombreSingular { get; }

    /// <param name="propietario"><see cref="PropietarioCatalogo.Global"/> para un catálogo global.</param>
    static abstract TSelf Crear(string descripcion, PropietarioCatalogo propietario, Guid? creadoPorCuentaId);
}
