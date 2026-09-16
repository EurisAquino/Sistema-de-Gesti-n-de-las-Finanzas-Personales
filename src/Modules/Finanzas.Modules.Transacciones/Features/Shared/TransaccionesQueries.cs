using System.Globalization;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features.Shared;

internal static class TransaccionesQueries
{
    /// <summary>Suma los montos de las transacciones activas agrupando por tipo en una sola consulta.</summary>
    public static async Task<TotalesPeriodo> CalcularTotalesAsync(this IQueryable<Transaccion> query, CancellationToken cancellationToken)
    {
        var totales = await query
            .Where(t => t.Estado == EstadoTransaccion.Activa)
            .GroupBy(t => t.Tipo)
            .Select(g => new { Tipo = g.Key, Total = g.Sum(t => t.Monto) })
            .ToListAsync(cancellationToken);

        return new TotalesPeriodo(
            totales.Where(t => t.Tipo == TipoTransaccion.Ingreso).Sum(t => t.Total),
            totales.Where(t => t.Tipo == TipoTransaccion.Egreso).Sum(t => t.Total));
    }

    /// <summary>Impide registrar o anular transacciones dentro de un período ya cerrado por un corte.</summary>
    public static async Task<Error?> ValidarPeriodoAbiertoAsync(
        this ICierrePeriodoConsulta cierres, int usuarioId, DateOnly fecha, CancellationToken cancellationToken)
    {
        var ultimoCorte = await cierres.ObtenerUltimaFechaCorteAsync(usuarioId, cancellationToken);
        return ultimoCorte is { } fechaCorte && fecha <= fechaCorte
            ? TransaccionesErrors.PeriodoCerrado(fechaCorte)
            : null;
    }
}

internal static class TransaccionesErrors
{
    public static Error NoEncontrada(int id) =>
        Error.NotFound("transacciones.no_encontrada", $"No existe la transacción No. {id}.");

    public static Error UsuarioNoEncontrado(int id) =>
        Error.BusinessRule("transacciones.usuario_no_encontrado", $"No existe un usuario con el identificador {id}.");

    public static Error UsuarioInactivo(string nombre) =>
        Error.BusinessRule("transacciones.usuario_inactivo", $"El usuario '{nombre}' está inactivo.");

    public static Error ConceptoNoEncontrado(TipoTransaccion tipo, int id) =>
        Error.BusinessRule("transacciones.concepto_no_encontrado", $"No existe un {NombreConcepto(tipo)} con el identificador {id}.");

    public static Error ConceptoInactivo(TipoTransaccion tipo, string descripcion) =>
        Error.BusinessRule("transacciones.concepto_inactivo", $"El {NombreConcepto(tipo)} '{descripcion}' está inactivo.");

    public static Error TipoPagoNoEncontrado(int id) =>
        Error.BusinessRule("transacciones.tipo_pago_no_encontrado", $"No existe un tipo de pago con el identificador {id}.");

    public static Error TipoPagoInactivo(string descripcion) =>
        Error.BusinessRule("transacciones.tipo_pago_inactivo", $"El tipo de pago '{descripcion}' está inactivo.");

    public static Error PeriodoCerrado(DateOnly fechaCorte) =>
        Error.BusinessRule(
            "transacciones.periodo_cerrado",
            $"El período contable está cerrado hasta el {fechaCorte.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}. " +
            "Revierta el corte para modificar transacciones de esas fechas.");

    private static string NombreConcepto(TipoTransaccion tipo) => tipo == TipoTransaccion.Egreso ? "gasto" : "ingreso";
}
