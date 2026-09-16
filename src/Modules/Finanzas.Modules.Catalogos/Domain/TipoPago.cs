namespace Finanzas.Modules.Catalogos.Domain;

/// <summary>Medio de pago: efectivo, tarjeta, cheque, etc.</summary>
internal sealed class TipoPago : CatalogoSimple, ICatalogoSimple<TipoPago>
{
    private TipoPago()
    {
    }

    public static string NombreSingular => "tipo de pago";

    public static TipoPago Crear(string descripcion, PropietarioCatalogo propietario, Guid? creadoPorCuentaId)
    {
        var tipo = new TipoPago();
        tipo.Actualizar(descripcion);
        tipo.AsignarAutoria(propietario, creadoPorCuentaId);
        return tipo;
    }
}
