using System.Linq.Expressions;
using FluentValidation;
using Finanzas.Modules.Catalogos.Domain;
using Finanzas.Modules.Catalogos.Features.Shared;
using Finanzas.SharedKernel.Results;

namespace Finanzas.Modules.Catalogos.Features.Ingresos;

public sealed record IngresoResponse(
    int Id,
    int TipoIngresoId,
    string TipoIngreso,
    string Descripcion,
    string Institucion,
    bool Activo,
    CatalogoAutoria Autoria) : IConAutoria<IngresoResponse>
{
    IngresoResponse IConAutoria<IngresoResponse>.ConAutoria(CatalogoAutoria autoria) => this with { Autoria = autoria };
}

public sealed record GuardarIngresoRequest(int TipoIngresoId, string Descripcion, string Institucion);

internal sealed class GuardarIngresoValidator : AbstractValidator<GuardarIngresoRequest>
{
    public GuardarIngresoValidator()
    {
        RuleFor(x => x.TipoIngresoId).GreaterThan(0).WithMessage("Seleccione el tipo de ingreso.");
        RuleFor(x => x.Descripcion)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La descripción es obligatoria.")
            .MaximumLength(Ingreso.DescripcionMaxLength).WithMessage("La descripción no puede exceder {MaxLength} caracteres.");
        RuleFor(x => x.Institucion)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La institución, empleador o cliente es obligatorio.")
            .MaximumLength(Ingreso.InstitucionMaxLength).WithMessage("La institución no puede exceder {MaxLength} caracteres.");
    }
}

internal static class IngresoQueries
{
    public static readonly Expression<Func<Ingreso, IngresoResponse>> Proyeccion = i => new IngresoResponse(
        i.Id,
        i.TipoIngresoId,
        i.TipoIngreso.Descripcion,
        i.Descripcion,
        i.Institucion,
        i.Activo,
        CatalogoAutoria.De(i.PropietarioCuentaId, i.PropietarioUsuarioId, i.CreadoPorCuentaId));

    public static Error NoEncontrado(int id) =>
        Error.NotFound("ingresos.no_encontrado", $"No existe un ingreso con el identificador {id}.");

    public static Error Duplicado(string descripcion) =>
        Error.Conflict("ingresos.descripcion_duplicada", $"Ya existe un ingreso con la descripción '{descripcion}'.");
}
