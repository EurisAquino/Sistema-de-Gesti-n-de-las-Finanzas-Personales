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
        if (!Enum.IsDefined(tipo))
        {
            throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo de transacción no soportado.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(usuarioId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(conceptoId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tipoPagoId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(monto);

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

    /// <summary>Las transacciones no se eliminan ni editan: se anulan para conservar la trazabilidad.</summary>
    public Result Anular()
    {
        if (Estado == EstadoTransaccion.Anulada)
        {
            return Error.BusinessRule("transacciones.ya_anulada", $"La transacción No. {Id} ya se encuentra anulada.");
        }

        Estado = EstadoTransaccion.Anulada;
        return Result.Success();
    }
}
