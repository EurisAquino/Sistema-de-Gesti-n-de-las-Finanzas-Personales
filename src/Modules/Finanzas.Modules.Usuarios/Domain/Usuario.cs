using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Periodos;

namespace Finanzas.Modules.Usuarios.Domain;

internal sealed class Usuario
{
    public const int NombreMaxLength = 150;

    private Usuario()
    {
    }

    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Cédula o RNC, almacenado solo con dígitos.</summary>
    public string Cedula { get; private set; } = string.Empty;

    public TipoPersona TipoPersona { get; private set; }

    /// <summary>Monto máximo de egresos por período; 0 indica que no hay límite.</summary>
    public decimal LimiteEgresos { get; private set; }

    /// <summary>Día del mes en que se cierra el período contable del usuario.</summary>
    public int DiaCorte { get; private set; }

    public bool Activo { get; private set; } = true;

    /// <summary>
    /// Cuenta de acceso titular de estos datos financieros. Una cuenta puede ser titular de varios usuarios
    /// financieros y, al iniciar sesión, elige con cuál opera; <c>null</c> si nadie tiene acceso personal a ellos.
    /// </summary>
    public Guid? CuentaId { get; private set; }

    public static Usuario Crear(string nombre, string cedula, TipoPersona tipoPersona, decimal limiteEgresos, int diaCorte)
    {
        var usuario = new Usuario();
        usuario.Actualizar(nombre, cedula, tipoPersona, limiteEgresos, diaCorte);
        return usuario;
    }

    public void Actualizar(string nombre, string cedula, TipoPersona tipoPersona, decimal limiteEgresos, int diaCorte)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);
        if (!DocumentoIdentidad.EsValido(cedula, tipoPersona))
        {
            throw new ArgumentException("El documento de identidad no es válido para el tipo de persona.", nameof(cedula));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(limiteEgresos);
        ArgumentOutOfRangeException.ThrowIfLessThan(diaCorte, PeriodoCorte.DiaCorteMinimo);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(diaCorte, PeriodoCorte.DiaCorteMaximo);

        Nombre = nombre.Trim();
        Cedula = DocumentoIdentidad.Normalizar(cedula);
        TipoPersona = tipoPersona;
        LimiteEgresos = limiteEgresos;
        DiaCorte = diaCorte;
    }

    public void CambiarEstado(bool activo) => Activo = activo;

    public void VincularCuenta(Guid? cuentaId)
    {
        if (cuentaId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de la cuenta no es válido.", nameof(cuentaId));
        }

        CuentaId = cuentaId;
    }
}
