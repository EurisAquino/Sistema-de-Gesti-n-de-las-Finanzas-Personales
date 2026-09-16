namespace Finanzas.Modules.Catalogos.Domain;

/// <summary>Naturaleza del egreso: gasto, inversión, costo, etc.</summary>
internal sealed class TipoEgreso : CatalogoSimple, ICatalogoSimple<TipoEgreso>
{
    private TipoEgreso()
    {
    }

    public static string NombreSingular => "tipo de egreso";

    public static TipoEgreso Crear(string descripcion, PropietarioCatalogo propietario, Guid? creadoPorCuentaId)
    {
        var tipo = new TipoEgreso();
        tipo.Actualizar(descripcion);
        tipo.AsignarAutoria(propietario, creadoPorCuentaId);
        return tipo;
    }
}
