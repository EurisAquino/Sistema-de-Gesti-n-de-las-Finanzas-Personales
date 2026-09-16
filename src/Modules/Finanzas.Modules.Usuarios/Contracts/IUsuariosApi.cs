using Finanzas.SharedKernel.Results;

namespace Finanzas.Modules.Usuarios.Contracts;

/// <param name="CuentaId">Cuenta de acceso titular; puede ser titular de varios usuarios financieros.</param>
public sealed record UsuarioInfo(int Id, string Nombre, string Cedula, decimal LimiteEgresos, int DiaCorte, bool Activo, Guid? CuentaId);

/// <summary>API pública del módulo de usuarios para el resto de los módulos.</summary>
public interface IUsuariosApi
{
    Task<UsuarioInfo?> ObtenerAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, UsuarioInfo>> ObtenerVariosAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);

    Task<IReadOnlyList<UsuarioInfo>> ListarActivosAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Usuario financiero con el que opera la sesión: el que eligió entre los vinculados a su cuenta o, si solo tiene uno, ese.
    /// Falla con <see cref="UsuariosContractErrors.CuentaSinVincular"/> o <see cref="UsuariosContractErrors.SeleccionRequerida"/>.
    /// </summary>
    Task<Result<UsuarioInfo>> ObtenerDeSesionAsync(CancellationToken cancellationToken);
}

/// <summary>Errores comunes a todos los endpoints de "mi cuenta" (mismo código en todos ellos).</summary>
public static class UsuariosContractErrors
{
    /// <summary>La cuenta autenticada no tiene un usuario financiero vinculado.</summary>
    public static readonly Error CuentaSinVincular = Error.NotFound(
        "usuarios.cuenta_sin_vincular",
        "Su cuenta aún no está vinculada a un usuario financiero. Contacte a un administrador.");

    /// <summary>La cuenta tiene varios usuarios financieros vinculados y la sesión aún no eligió con cuál opera.</summary>
    public static readonly Error SeleccionRequerida = Error.Conflict(
        "usuarios.seleccion_requerida",
        "Su cuenta tiene varios usuarios vinculados. Seleccione con cuál desea continuar.");
}
