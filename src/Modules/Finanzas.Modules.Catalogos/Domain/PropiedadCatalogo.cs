namespace Finanzas.Modules.Catalogos.Domain;

/// <summary>
/// Propietario de un registro de catálogo. Sin propietario es un catálogo <b>global</b> (creado por un administrador o
/// por las migraciones) visible para todos; con propietario es <b>personal</b> y solo lo ve ese usuario financiero,
/// aunque otros usuarios compartan su cuenta de acceso.
/// </summary>
/// <param name="CuentaId">Cuenta titular del usuario financiero cuando se creó el registro.</param>
/// <param name="UsuarioId">Usuario financiero dueño del registro.</param>
internal readonly record struct PropietarioCatalogo(Guid? CuentaId, int? UsuarioId)
{
    public static PropietarioCatalogo Global => default;

    public bool EsGlobal => CuentaId is null;

    public static PropietarioCatalogo Personal(Guid cuentaId, int usuarioId) => new(cuentaId, usuarioId);
}

internal interface ICatalogoConPropietario
{
    Guid? PropietarioCuentaId { get; }

    int? PropietarioUsuarioId { get; }

    Guid? CreadoPorCuentaId { get; }
}

/// <summary>Reglas de visibilidad y modificación de los catálogos.</summary>
internal static class PropiedadCatalogo
{
    public static bool EsGlobal(this ICatalogoConPropietario catalogo) => catalogo.PropietarioCuentaId is null;

    /// <summary>Un catálogo es visible para un usuario financiero si es global o le pertenece.</summary>
    public static bool EsVisiblePara(this ICatalogoConPropietario catalogo, int? usuarioId) =>
        catalogo.PropietarioCuentaId is null || (usuarioId is not null && catalogo.PropietarioUsuarioId == usuarioId);

    /// <summary>El administrador modifica cualquier catálogo; un usuario financiero, solo los suyos (nunca los globales).</summary>
    public static bool PuedeModificar(this ICatalogoConPropietario catalogo, int? usuarioId, bool esAdmin) =>
        esAdmin || (catalogo.PropietarioCuentaId is not null && usuarioId is not null && catalogo.PropietarioUsuarioId == usuarioId);

    public static void ValidarAutoria(PropietarioCatalogo propietario, Guid? creadoPorCuentaId)
    {
        if (propietario.CuentaId == Guid.Empty || creadoPorCuentaId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de la cuenta no es válido.");
        }

        if (propietario.UsuarioId <= 0)
        {
            throw new ArgumentException("El identificador del usuario financiero no es válido.", nameof(propietario));
        }

        if ((propietario.CuentaId is null) != (propietario.UsuarioId is null))
        {
            throw new ArgumentException("Un catálogo personal debe indicar la cuenta y el usuario financiero propietarios.", nameof(propietario));
        }

        if (!propietario.EsGlobal && creadoPorCuentaId is null)
        {
            throw new ArgumentException("Un catálogo personal debe registrar la cuenta que lo creó.", nameof(creadoPorCuentaId));
        }
    }
}
