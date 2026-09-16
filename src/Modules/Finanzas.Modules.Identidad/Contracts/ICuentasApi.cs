namespace Finanzas.Modules.Identidad.Contracts;

/// <summary>Datos mínimos y seguros de una cuenta de acceso, para otros módulos.</summary>
public sealed record CuentaInfo(Guid Id, string UserName, bool IsActive);

/// <summary>API pública del módulo de identidad para el resto de los módulos.</summary>
public interface ICuentasApi
{
    Task<CuentaInfo?> ObtenerAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, CuentaInfo>> ObtenerVariasAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>Audita el cambio del usuario financiero vinculado a una cuenta. El actor es el usuario autenticado.</summary>
    Task RegistrarCambioUsuarioFinancieroAsync(Guid cuentaId, int? usuarioAnteriorId, int? usuarioNuevoId, CancellationToken cancellationToken);

    /// <summary>
    /// Guarda en la sesión actual el usuario financiero con el que opera la cuenta autenticada.
    /// Quien llama debe haber verificado antes que ese usuario está vinculado a la cuenta.
    /// </summary>
    Task EstablecerUsuarioFinancieroDeSesionAsync(int usuarioId, CancellationToken cancellationToken);
}
