using Finanzas.Modules.Catalogos.Domain;
using Finanzas.Modules.Identidad.Contracts;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Catalogos.Features.Shared;

public enum AlcanceCatalogo
{
    Todos,
    Globales,
    Personales
}

/// <summary>
/// Origen del registro visto por quien consulta. Un usuario solo recibe la identidad de sus propios registros;
/// el administrador recibe además los nombres del usuario financiero propietario, de su cuenta y del creador.
/// </summary>
public sealed record CatalogoAutoria(
    bool EsGlobal,
    bool Editable,
    Guid? PropietarioCuentaId,
    string? Propietario,
    int? PropietarioUsuarioId,
    string? PropietarioUsuario,
    Guid? CreadoPorCuentaId,
    string? CreadoPor)
{
    internal static CatalogoAutoria De(Guid? propietarioCuentaId, int? propietarioUsuarioId, Guid? creadoPorCuentaId) =>
        new(propietarioCuentaId is null, Editable: false, propietarioCuentaId, null, propietarioUsuarioId, null, creadoPorCuentaId, null);
}

/// <summary>Respuesta de catálogo cuya autoría se completa según quien consulta.</summary>
internal interface IConAutoria<out T>
{
    CatalogoAutoria Autoria { get; }

    T ConAutoria(CatalogoAutoria autoria);
}

/// <summary>
/// Aplica la propiedad de los catálogos a la sesión: qué registros ve, cuáles puede modificar y quién es el propietario
/// de un registro nuevo. Los personales pertenecen al usuario financiero con el que opera la sesión, no a la cuenta:
/// dos usuarios que comparten cuenta no ven los catálogos del otro.
/// </summary>
internal sealed class AccesoCatalogos(ICurrentUser currentUser, ICuentasApi cuentas, IUsuariosApi usuarios)
{
    public static readonly Error SoloLectura = Error.Forbidden(
        "catalogos.solo_lectura",
        "Este catálogo es global: solo un administrador puede modificarlo. Cree un catálogo propio si necesita otro valor.");

    private Result<UsuarioInfo>? _usuarioSesion;

    public bool EsAdmin => currentUser.IsAdmin;

    public Guid CuentaId => currentUser.UserId;

    /// <summary>Un administrador crea catálogos globales; cualquier otra cuenta, catálogos personales del usuario con el que opera.</summary>
    public async Task<Result<PropietarioCatalogo>> PropietarioParaNuevoAsync(CancellationToken cancellationToken)
    {
        if (EsAdmin)
        {
            return PropietarioCatalogo.Global;
        }

        var usuario = await UsuarioSesionAsync(cancellationToken);
        return usuario.IsSuccess ? PropietarioCatalogo.Personal(CuentaId, usuario.Value.Id) : usuario.Error;
    }

    /// <summary>
    /// El administrador ve todo; los demás, los globales y los de su usuario financiero.
    /// Una sesión sin usuario financiero (sin vínculo o sin elegir) solo ve los globales.
    /// </summary>
    public async Task<IQueryable<T>> VisiblesAsync<T>(IQueryable<T> query, CancellationToken cancellationToken)
        where T : class, ICatalogoConPropietario =>
        EsAdmin ? query : query.VisiblesPara(await UsuarioSesionIdAsync(cancellationToken));

    public async Task<IQueryable<T>> FiltrarAsync<T>(
        IQueryable<T> query, AlcanceCatalogo? alcance, Guid? propietarioCuentaId, int? propietarioUsuarioId, CancellationToken cancellationToken)
        where T : class, ICatalogoConPropietario
    {
        query = await VisiblesAsync(query, cancellationToken);

        query = alcance switch
        {
            AlcanceCatalogo.Globales => query.DelPropietario(null),
            AlcanceCatalogo.Personales => query.Where(x => EF.Property<Guid?>(x, ConsultasPropiedad.Columna) != null),
            _ => query
        };

        // Solo el administrador puede consultar los catálogos de una cuenta o de un usuario financiero concreto.
        if (!EsAdmin)
        {
            return query;
        }

        if (propietarioCuentaId is { } cuenta)
        {
            query = query.DelPropietario(cuenta);
        }

        return propietarioUsuarioId is { } usuario ? query.DelUsuario(usuario) : query;
    }

    public async Task<Error?> ValidarModificacionAsync(ICatalogoConPropietario catalogo, CancellationToken cancellationToken) =>
        EsAdmin || catalogo.PuedeModificar(await UsuarioSesionIdAsync(cancellationToken), esAdmin: false) ? null : SoloLectura;

    public async Task<IReadOnlyList<T>> CompletarAsync<T>(IReadOnlyList<T> items, CancellationToken cancellationToken)
        where T : IConAutoria<T>
    {
        if (items.Count == 0)
        {
            return items;
        }

        var esAdmin = EsAdmin;
        var usuarioId = esAdmin ? null : await UsuarioSesionIdAsync(cancellationToken);
        IReadOnlyDictionary<Guid, CuentaInfo> nombres = esAdmin
            ? await cuentas.ObtenerVariasAsync(
                items.SelectMany(i => new[] { i.Autoria.PropietarioCuentaId, i.Autoria.CreadoPorCuentaId }).OfType<Guid>().Distinct().ToList(),
                cancellationToken)
            : new Dictionary<Guid, CuentaInfo>();
        IReadOnlyDictionary<int, UsuarioInfo> propietarios = esAdmin
            ? await usuarios.ObtenerVariosAsync(items.Select(i => i.Autoria.PropietarioUsuarioId).OfType<int>().Distinct().ToList(), cancellationToken)
            : new Dictionary<int, UsuarioInfo>();

        string? Nombre(Guid? id) => id is { } valor && nombres.TryGetValue(valor, out var cuenta) ? cuenta.UserName : null;
        string? NombreUsuario(int? id) => id is { } valor && propietarios.TryGetValue(valor, out var usuario) ? usuario.Nombre : null;

        return items
            .Select(item =>
            {
                var autoria = item.Autoria;
                var esPropio = !autoria.EsGlobal && usuarioId is not null && autoria.PropietarioUsuarioId == usuarioId;
                return item.ConAutoria(esAdmin
                    ? autoria with
                    {
                        Editable = true,
                        Propietario = Nombre(autoria.PropietarioCuentaId),
                        PropietarioUsuario = NombreUsuario(autoria.PropietarioUsuarioId),
                        CreadoPor = Nombre(autoria.CreadoPorCuentaId)
                    }
                    : autoria with
                    {
                        Editable = esPropio,
                        PropietarioCuentaId = esPropio ? autoria.PropietarioCuentaId : null,
                        PropietarioUsuarioId = esPropio ? autoria.PropietarioUsuarioId : null,
                        CreadoPorCuentaId = null,
                        Propietario = null,
                        PropietarioUsuario = null,
                        CreadoPor = null
                    });
            })
            .ToList();
    }

    public async Task<T> CompletarUnoAsync<T>(T item, CancellationToken cancellationToken)
        where T : IConAutoria<T> =>
        (await CompletarAsync([item], cancellationToken))[0];

    /// <summary>Usuario financiero de la sesión; se resuelve una sola vez por solicitud.</summary>
    private async Task<Result<UsuarioInfo>> UsuarioSesionAsync(CancellationToken cancellationToken) =>
        _usuarioSesion ??= await usuarios.ObtenerDeSesionAsync(cancellationToken);

    private async Task<int?> UsuarioSesionIdAsync(CancellationToken cancellationToken)
    {
        var usuario = await UsuarioSesionAsync(cancellationToken);
        return usuario.IsSuccess ? usuario.Value.Id : null;
    }
}

internal static class ConsultasPropiedad
{
    public const string Columna = nameof(ICatalogoConPropietario.PropietarioCuentaId);
    public const string ColumnaUsuario = nameof(ICatalogoConPropietario.PropietarioUsuarioId);

    public static IQueryable<T> DelPropietario<T>(this IQueryable<T> query, Guid? propietarioCuentaId)
        where T : class =>
        propietarioCuentaId is null
            ? query.Where(x => EF.Property<Guid?>(x, Columna) == null)
            : query.Where(x => EF.Property<Guid?>(x, Columna) == propietarioCuentaId);

    public static IQueryable<T> DelUsuario<T>(this IQueryable<T> query, int propietarioUsuarioId)
        where T : class =>
        query.Where(x => EF.Property<int?>(x, ColumnaUsuario) == propietarioUsuarioId);

    /// <summary>
    /// Registros visibles para un usuario financiero: los globales más los suyos. Con <c>null</c> (catálogo global o sesión
    /// sin usuario financiero) solo los globales. Se usa para la visibilidad, las referencias entre catálogos y el ámbito
    /// de las descripciones duplicadas.
    /// </summary>
    public static IQueryable<T> VisiblesPara<T>(this IQueryable<T> query, int? propietarioUsuarioId)
        where T : class =>
        propietarioUsuarioId is null
            ? query.Where(x => EF.Property<Guid?>(x, Columna) == null)
            : query.Where(x => EF.Property<Guid?>(x, Columna) == null || EF.Property<int?>(x, ColumnaUsuario) == propietarioUsuarioId);
}
