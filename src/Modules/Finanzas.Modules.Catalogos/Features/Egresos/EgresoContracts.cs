using System.Linq.Expressions;
using FluentValidation;
using Finanzas.Modules.Catalogos.Domain;
using Finanzas.Modules.Catalogos.Features.Shared;
using Finanzas.Modules.Catalogos.Infrastructure;
using Finanzas.SharedKernel.Results;

namespace Finanzas.Modules.Catalogos.Features.Egresos;

public sealed record EgresoResponse(
    int Id,
    int TipoEgresoId,
    string TipoEgreso,
    int RenglonEgresoId,
    string RenglonEgreso,
    int TipoPagoDefectoId,
    string TipoPagoDefecto,
    string Descripcion,
    bool Activo,
    CatalogoAutoria Autoria) : IConAutoria<EgresoResponse>
{
    EgresoResponse IConAutoria<EgresoResponse>.ConAutoria(CatalogoAutoria autoria) => this with { Autoria = autoria };
}

public sealed record GuardarEgresoRequest(int TipoEgresoId, int RenglonEgresoId, int TipoPagoDefectoId, string Descripcion);

internal sealed class GuardarEgresoValidator : AbstractValidator<GuardarEgresoRequest>
{
    public GuardarEgresoValidator()
    {
        RuleFor(x => x.TipoEgresoId).GreaterThan(0).WithMessage("Seleccione el tipo de egreso.");
        RuleFor(x => x.RenglonEgresoId).GreaterThan(0).WithMessage("Seleccione el renglón de egreso.");
        RuleFor(x => x.TipoPagoDefectoId).GreaterThan(0).WithMessage("Seleccione el tipo de pago por defecto.");
        RuleFor(x => x.Descripcion)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La descripción es obligatoria.")
            .MaximumLength(Egreso.DescripcionMaxLength).WithMessage("La descripción no puede exceder {MaxLength} caracteres.");
    }
}

internal static class EgresoQueries
{
    public static readonly Expression<Func<Egreso, EgresoResponse>> Proyeccion = e => new EgresoResponse(
        e.Id,
        e.TipoEgresoId,
        e.TipoEgreso.Descripcion,
        e.RenglonEgresoId,
        e.RenglonEgreso.Descripcion,
        e.TipoPagoDefectoId,
        e.TipoPagoDefecto.Descripcion,
        e.Descripcion,
        e.Activo,
        CatalogoAutoria.De(e.PropietarioCuentaId, e.PropietarioUsuarioId, e.CreadoPorCuentaId));

    public static Error NoEncontrado(int id) =>
        Error.NotFound("egresos.no_encontrado", $"No existe un egreso con el identificador {id}.");

    public static Error Duplicado(string descripcion) =>
        Error.Conflict("egresos.descripcion_duplicada", $"Ya existe un egreso con la descripción '{descripcion}'.");

    /// <summary>Las referencias deben ser visibles para el usuario propietario del egreso (catálogos globales o suyos).</summary>
    public static async Task<Error?> ValidarReferenciasAsync(
        this CatalogosDbContext db, GuardarEgresoRequest request, Egreso? actual, int? propietarioUsuarioId, CancellationToken cancellationToken) =>
        await db.ValidarReferenciaAsync<TipoEgreso>(request.TipoEgresoId, actual?.TipoEgresoId, propietarioUsuarioId, cancellationToken)
        ?? await db.ValidarReferenciaAsync<RenglonEgreso>(request.RenglonEgresoId, actual?.RenglonEgresoId, propietarioUsuarioId, cancellationToken)
        ?? await db.ValidarReferenciaAsync<TipoPago>(request.TipoPagoDefectoId, actual?.TipoPagoDefectoId, propietarioUsuarioId, cancellationToken);
}
