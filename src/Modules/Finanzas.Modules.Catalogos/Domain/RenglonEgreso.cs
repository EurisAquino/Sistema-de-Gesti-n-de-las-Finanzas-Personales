namespace Finanzas.Modules.Catalogos.Domain;

/// <summary>Clasificación del egreso: comida, combustible, recreación, etc.</summary>
internal sealed class RenglonEgreso : CatalogoSimple, ICatalogoSimple<RenglonEgreso>
{
    private RenglonEgreso()
    {
    }

    public static string NombreSingular => "renglón de egreso";

    public static RenglonEgreso Crear(string descripcion, PropietarioCatalogo propietario, Guid? creadoPorCuentaId)
    {
        var renglon = new RenglonEgreso();
        renglon.Actualizar(descripcion);
        renglon.AsignarAutoria(propietario, creadoPorCuentaId);
        return renglon;
    }
}
