namespace Finanzas.Modules.Catalogos.Domain;

/// <summary>Origen del ingreso: salario base, horas extras, comisiones, etc.</summary>
internal sealed class TipoIngreso : CatalogoSimple, ICatalogoSimple<TipoIngreso>
{
    private TipoIngreso()
    {
    }

    public static string NombreSingular => "tipo de ingreso";

    public static TipoIngreso Crear(string descripcion, PropietarioCatalogo propietario, Guid? creadoPorCuentaId)
    {
        var tipo = new TipoIngreso();
        tipo.Actualizar(descripcion);
        tipo.AsignarAutoria(propietario, creadoPorCuentaId);
        return tipo;
    }
}
