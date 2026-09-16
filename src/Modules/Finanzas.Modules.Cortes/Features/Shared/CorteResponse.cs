using System.Globalization;
using FluentValidation;
using Finanzas.Modules.Cortes.Domain;
using Finanzas.SharedKernel.Results;

namespace Finanzas.Modules.Cortes.Features.Shared;

public sealed record CorteResponse(
    int Id,
    int UsuarioId,
    string Usuario,
    int Anio,
    int Mes,
    DateOnly FechaDesde,
    DateOnly FechaCorte,
    decimal BalanceInicial,
    decimal TotalIngresos,
    decimal TotalEgresos,
    decimal BalanceAlCorte,
    DateTime FechaProceso,
    Guid? ProcesadoPorCuentaId,
    string? ProcesadoPor);

/// <summary>Identifica el corte de un usuario para un año y mes.</summary>
public sealed record PeriodoCorteRequest(int UsuarioId, int Anio, int Mes) : IPeriodoCorte;

internal interface IPeriodoCorte
{
    int Anio { get; }

    int Mes { get; }
}

internal sealed class PeriodoCorteRequestValidator : PeriodoCorteValidator<PeriodoCorteRequest>
{
    public PeriodoCorteRequestValidator() =>
        RuleFor(x => x.UsuarioId).GreaterThan(0).WithMessage("Seleccione el usuario.");
}

internal abstract class PeriodoCorteValidator<T> : AbstractValidator<T>
    where T : IPeriodoCorte
{
    protected PeriodoCorteValidator()
    {
        RuleFor(x => x.Anio).InclusiveBetween(CortesReglas.AnioMinimo, CortesReglas.AnioMaximo).WithMessage("El año debe estar entre {From} y {To}.");
        RuleFor(x => x.Mes).InclusiveBetween(1, 12).WithMessage("El mes debe estar entre 1 y 12.");
    }
}

internal static class CortesReglas
{
    public const int AnioMinimo = 2000;
    public const int AnioMaximo = 2100;
}

internal static class CorteMapping
{
    public static CorteResponse ToResponse(this CorteMensual corte, string usuario, string? procesadoPor) => new(
        corte.Id,
        corte.UsuarioId,
        usuario,
        corte.Anio,
        corte.Mes,
        corte.FechaDesde,
        corte.FechaCorte,
        corte.BalanceInicial,
        corte.TotalIngresos,
        corte.TotalEgresos,
        corte.BalanceAlCorte,
        corte.FechaProceso,
        corte.ProcesadoPorCuentaId,
        procesadoPor);
}

internal static class CortesErrors
{
    public static Error NoEncontrado(int id) =>
        Error.NotFound("cortes.no_encontrado", $"No existe un corte con el identificador {id}.");

    public static Error UsuarioNoEncontrado(int id) =>
        Error.NotFound("cortes.usuario_no_encontrado", $"No existe un usuario con el identificador {id}.");

    public static Error PeriodoNoFinalizado(int anio, int mes, DateOnly fechaCorte) =>
        Error.BusinessRule(
            "cortes.periodo_no_finalizado",
            $"El período {Periodo(anio, mes)} aún no ha llegado a su fecha de corte ({Fecha(fechaCorte)}).");

    public static Error CorteExistente(string usuario, int anio, int mes) =>
        Error.Conflict("cortes.existente", $"El corte de {Periodo(anio, mes)} para '{usuario}' ya fue procesado.");

    public static Error FueraDeSecuencia(int anio, int mes) =>
        Error.BusinessRule(
            "cortes.fuera_de_secuencia",
            $"Los cortes deben procesarse en orden. El siguiente corte pendiente es {Periodo(anio, mes)}.");

    public static Error NoEsUltimoCorte() =>
        Error.BusinessRule("cortes.no_es_ultimo", "Solo puede revertirse el último corte procesado del usuario.");

    private static string Periodo(int anio, int mes) => $"{mes:00}/{anio}";

    private static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
