using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Results;

namespace Finanzas.Modules.Transacciones.Domain;

internal sealed class Transaccion
{
    public const int ComentarioMaxLength = 500;

    private Transaccion()
    {
    }

    /// <summary>No. de transacción.</summary>
    public int Id { get; private set; }

    public TipoTransaccion Tipo { get; private set; }

    public int UsuarioId { get; private set; }

    /// <summary>Identificador del egreso o ingreso del catálogo, según <see cref="Tipo"/>.</summary>
    public int ConceptoId { get; private set; }

    public int TipoPagoId { get; private set; }

    public DateOnly FechaTransaccion { get; private set; }

    public DateTime FechaRegistro { get; private set; }

    public decimal Monto { get; private set; }

    /// <summary>Número de tarjeta enmascarado (solo últimos 4 dígitos).</summary>
    public string? NumeroTarjeta { get; private set; }

    public string? Comentario { get; private set; }

    public EstadoTransaccion Estado { get; private set; }

    /// <summary>Fecha (UTC) de la última edición; null si nunca se ha editado.</summary>
    public DateTime? FechaModificacion { get; private set; }

    public static Transaccion Registrar(
        TipoTransaccion tipo,
        int usuarioId,
        int conceptoId,
        int tipoPagoId,
        DateOnly fechaTransaccion,
        decimal monto,
        string? numeroTarjeta,
        string? comentario,
        DateTime fechaRegistroUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);
        ValidarDatos(tipo, conceptoId, tipoPagoId, monto);

        return new Transaccion
        {
            Tipo = tipo,
            UsuarioId = usuarioId,
            ConceptoId = conceptoId,
            TipoPagoId = tipoPagoId,
            FechaTransaccion = fechaTransaccion,
            FechaRegistro = fechaRegistroUtc,
            Monto = monto,
            NumeroTarjeta = string.IsNullOrWhiteSpace(numeroTarjeta) ? null : TarjetaCredito.Enmascarar(numeroTarjeta),
            Comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim(),
            Estado = EstadoTransaccion.Activa
        };
    }

    /// <summary>Una transacción anulada ya no cuenta en los totales y no se puede editar.</summary>
    public Result VerificarEditable() =>
        Estado == EstadoTransaccion.Anulada
            ? Error.BusinessRule("transacciones.anulada_no_editable", $"La transacción No. {Id} está anulada y no se puede editar.")
            : Result.Success();

    /// <summary>
    /// Corrige los datos de una transacción activa. El número, el usuario y la fecha de registro no cambian.
    /// El número de tarjeta puede venir completo (se enmascara), igual al enmascarado actual (se conserva) o vacío (se quita).
    /// </summary>
    public Result Editar(
        TipoTransaccion tipo,
        int conceptoId,
        int tipoPagoId,
        DateOnly fechaTransaccion,
        decimal monto,
        string? numeroTarjeta,
        string? comentario,
        DateTime fechaModificacionUtc)
    {
        var editable = VerificarEditable();
        if (!editable.IsSuccess)
        {
            return editable;
        }

        ValidarDatos(tipo, conceptoId, tipoPagoId, monto);

        string? tarjeta;
        if (string.IsNullOrWhiteSpace(numeroTarjeta))
        {
            tarjeta = null;
        }
        else if (TarjetaCredito.EsEnmascarada(numeroTarjeta))
        {
            if (numeroTarjeta.Trim() != NumeroTarjeta)
            {
                return Error.BusinessRule(
                    "transacciones.tarjeta_enmascarada",
                    "Para cambiar el número de tarjeta escríbalo completo; el número enmascarado solo sirve para conservar el registrado.");
            }

            tarjeta = NumeroTarjeta;
        }
        else
        {
            tarjeta = TarjetaCredito.Enmascarar(numeroTarjeta);
        }

        Tipo = tipo;
        ConceptoId = conceptoId;
        TipoPagoId = tipoPagoId;
        FechaTransaccion = fechaTransaccion;
        Monto = monto;
        NumeroTarjeta = tarjeta;
        Comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        FechaModificacion = fechaModificacionUtc;
        return Result.Success();
    }

    /// <summary>Las transacciones no se eliminan: se anulan para conservar la trazabilidad.</summary>
    public Result Anular()
    {
        if (Estado == EstadoTransaccion.Anulada)
        {
            return Error.BusinessRule("transacciones.ya_anulada", $"La transacción No. {Id} ya se encuentra anulada.");
        }

        Estado = EstadoTransaccion.Anulada;
        return Result.Success();
    }

    private static void ValidarDatos(TipoTransaccion tipo, int conceptoId, int tipoPagoId, decimal monto)
    {
        if (!Enum.IsDefined(tipo))
        {
            throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo de transacción no soportado.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(conceptoId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tipoPagoId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(monto);
    }
}
