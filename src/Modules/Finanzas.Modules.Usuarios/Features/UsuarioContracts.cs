using System.Linq.Expressions;
using FluentValidation;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.Modules.Usuarios.Domain;
using Finanzas.SharedKernel.Periodos;
using Finanzas.SharedKernel.Results;

namespace Finanzas.Modules.Usuarios.Features;

public sealed record UsuarioResponse(
    int Id,
    string Nombre,
    string Cedula,
    TipoPersona TipoPersona,
    decimal LimiteEgresos,
    int DiaCorte,
    bool Activo,
    Guid? CuentaId);

public sealed record GuardarUsuarioRequest(
    string Nombre,
    string Cedula,
    TipoPersona TipoPersona,
    decimal LimiteEgresos,
    int DiaCorte);

internal sealed class GuardarUsuarioValidator : AbstractValidator<GuardarUsuarioRequest>
{
    public GuardarUsuarioValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(Usuario.NombreMaxLength).WithMessage("El nombre no puede exceder {MaxLength} caracteres.");

        RuleFor(x => x.TipoPersona)
            .IsInEnum().WithMessage("El tipo de persona debe ser Física o Jurídica.");

        RuleFor(x => x.Cedula)
            .NotEmpty().WithMessage(x => x.TipoPersona == TipoPersona.Juridica ? "El RNC es obligatorio." : "La cédula es obligatoria.")
            .Must((request, cedula) => DocumentoIdentidad.EsValido(cedula, request.TipoPersona))
            .WithMessage(x => x.TipoPersona == TipoPersona.Juridica
                ? $"El RNC debe contener {DocumentoIdentidad.LongitudRnc} dígitos."
                : $"La cédula debe contener {DocumentoIdentidad.LongitudCedula} dígitos.");

        RuleFor(x => x.LimiteEgresos)
            .GreaterThanOrEqualTo(0).WithMessage("El límite de egresos no puede ser negativo.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El límite de egresos admite hasta 2 decimales.");

        RuleFor(x => x.DiaCorte)
            .InclusiveBetween(PeriodoCorte.DiaCorteMinimo, PeriodoCorte.DiaCorteMaximo)
            .WithMessage("El día de corte debe estar entre {From} y {To}.");
    }
}

internal static class UsuarioQueries
{
    public static readonly Expression<Func<Usuario, UsuarioResponse>> Proyeccion = u =>
        new UsuarioResponse(u.Id, u.Nombre, u.Cedula, u.TipoPersona, u.LimiteEgresos, u.DiaCorte, u.Activo, u.CuentaId);

    public static readonly Error CuentaInexistente = Error.BusinessRule(
        "usuarios.cuenta_inexistente", "La cuenta de acceso indicada no existe.");

    public static Error NoEncontrado(int id) =>
        Error.NotFound("usuarios.no_encontrado", $"No existe un usuario con el identificador {id}.");

    public static Error CedulaDuplicada(string cedula) =>
        Error.Conflict("usuarios.cedula_duplicada", $"Ya existe un usuario registrado con el documento {cedula}.");

    public static UsuarioResponse ToResponse(this Usuario u) =>
        new(u.Id, u.Nombre, u.Cedula, u.TipoPersona, u.LimiteEgresos, u.DiaCorte, u.Activo, u.CuentaId);
}
