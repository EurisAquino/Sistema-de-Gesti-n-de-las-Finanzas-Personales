using FluentValidation;
using Finanzas.Modules.Catalogos.Contracts;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Time;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Transacciones.Features;

public sealed record RegistrarTransaccionRequest(
    TipoTransaccion Tipo,
    int UsuarioId,
    int ConceptoId,
    int TipoPagoId,
    DateOnly FechaTransaccion,
    decimal Monto,
    string? NumeroTarjeta,
    string? Comentario) : IDatosTransaccion;

/// <summary>Datos comunes al registro administrativo y al registro de transacciones propias.</summary>
internal interface IDatosTransaccion
{
    TipoTransaccion Tipo { get; }

    int ConceptoId { get; }

    int TipoPagoId { get; }

    DateOnly FechaTransaccion { get; }

    decimal Monto { get; }

    string? NumeroTarjeta { get; }

    string? Comentario { get; }
}

/// <summary>Resultado del registro. <see cref="EstadoLimite"/> solo se informa para egresos.</summary>
public sealed record TransaccionRegistradaResponse(TransaccionResponse Transaccion, EstadoLimiteEgresos? EstadoLimite);

internal sealed class RegistrarTransaccionValidator : DatosTransaccionValidator<RegistrarTransaccionRequest>
{
    public RegistrarTransaccionValidator(TimeProvider clock) : base(clock) =>
        RuleFor(x => x.UsuarioId).GreaterThan(0).WithMessage("Seleccione el usuario.");
}

internal abstract class DatosTransaccionValidator<T> : AbstractValidator<T>
    where T : IDatosTransaccion
{
    protected DatosTransaccionValidator(TimeProvider clock)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Tipo).IsInEnum().WithMessage("El tipo de transacción debe ser Ingreso o Egreso.");
        RuleFor(x => x.ConceptoId).GreaterThan(0)
            .WithMessage(x => x.Tipo == TipoTransaccion.Ingreso ? "Seleccione el ingreso." : "Seleccione el gasto.");
        RuleFor(x => x.TipoPagoId).GreaterThan(0).WithMessage("Seleccione el tipo de pago.");

        RuleFor(x => x.FechaTransaccion)
            .NotEmpty().WithMessage("La fecha de la transacción es obligatoria.")
            .Must(fecha => fecha <= clock.Hoy()).WithMessage("La fecha de la transacción no puede ser futura.");

        RuleFor(x => x.Monto)
            .GreaterThan(0).WithMessage("El monto debe ser mayor que cero.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("El monto admite hasta 2 decimales.");

        RuleFor(x => x.NumeroTarjeta)
            .Must(TarjetaCredito.EsValida).WithMessage("El número de tarjeta no es válido.")
            .When(x => !string.IsNullOrWhiteSpace(x.NumeroTarjeta));

        RuleFor(x => x.Comentario)
            .MaximumLength(Transaccion.ComentarioMaxLength).WithMessage("El comentario no puede exceder {MaxLength} caracteres.");
    }
}

internal sealed class RegistrarTransaccionHandler(
    TransaccionesDbContext db,
    IUsuariosApi usuarios,
    ICatalogosApi catalogos,
    ICierrePeriodoConsulta cierres,
    LimiteEgresosService limites,
    TimeProvider clock) : IHandler
{
    public async Task<Result<TransaccionRegistradaResponse>> HandleAsync(
        RegistrarTransaccionRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerAsync(request.UsuarioId, cancellationToken);
        if (usuario is null)
        {
            return TransaccionesErrors.UsuarioNoEncontrado(request.UsuarioId);
        }

        if (!usuario.Activo)
        {
            return TransaccionesErrors.UsuarioInactivo(usuario.Nombre);
        }

        // Un concepto o tipo de pago personal de otro usuario financiero se trata como inexistente para este.
        var concepto = await catalogos.ObtenerConceptoAsync(request.Tipo, request.ConceptoId, cancellationToken);
        if (concepto is null || !concepto.EsVisiblePara(usuario.Id))
        {
            return TransaccionesErrors.ConceptoNoEncontrado(request.Tipo, request.ConceptoId);
        }

        if (!concepto.Activo)
        {
            return TransaccionesErrors.ConceptoInactivo(request.Tipo, concepto.Descripcion);
        }

        var tipoPago = await catalogos.ObtenerTipoPagoAsync(request.TipoPagoId, cancellationToken);
        if (tipoPago is null || !tipoPago.EsVisiblePara(usuario.Id))
        {
            return TransaccionesErrors.TipoPagoNoEncontrado(request.TipoPagoId);
        }

        if (!tipoPago.Activo)
        {
            return TransaccionesErrors.TipoPagoInactivo(tipoPago.Descripcion);
        }

        var errorPeriodo = await cierres.ValidarPeriodoAbiertoAsync(usuario.Id, request.FechaTransaccion, cancellationToken);
        if (errorPeriodo is not null)
        {
            return errorPeriodo;
        }

        var transaccion = Transaccion.Registrar(
            request.Tipo,
            usuario.Id,
            concepto.Id,
            tipoPago.Id,
            request.FechaTransaccion,
            request.Monto,
            request.NumeroTarjeta,
            request.Comentario,
            clock.AhoraUtc());

        db.Transacciones.Add(transaccion);
        await db.SaveChangesAsync(cancellationToken);

        var estadoLimite = request.Tipo == TipoTransaccion.Egreso
            ? await limites.EvaluarAsync(usuario, request.FechaTransaccion, cancellationToken)
            : null;

        return new TransaccionRegistradaResponse(
            TransaccionEnriquecedor.Mapear(transaccion, usuario.Nombre, concepto, tipoPago.Descripcion),
            estadoLimite);
    }
}

internal static class RegistrarTransaccionEndpoint
{
    public static void MapRegistrarTransaccion(this IEndpointRouteBuilder transacciones) =>
        transacciones.MapPost("/", async (RegistrarTransaccionRequest request, HttpContext http, RegistrarTransaccionHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreated(http, r => r.Transaccion.Id))
            .WithRequestValidation<RegistrarTransaccionRequest>();
}
