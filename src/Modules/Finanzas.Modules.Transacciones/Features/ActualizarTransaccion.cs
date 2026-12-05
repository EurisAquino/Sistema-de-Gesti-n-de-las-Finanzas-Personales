using System.Text.Json.Serialization;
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
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features;

/// <summary>
/// Datos editables de una transacción. El usuario propietario no cambia, por eso no se acepta UsuarioId
/// (un campo adicional hace fallar la solicitud en lugar de ignorarse).
/// <see cref="NumeroTarjeta"/> admite el número completo (se enmascara), el enmascarado actual (se conserva) o vacío (se quita).
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ActualizarTransaccionRequest(
    TipoTransaccion Tipo,
    int ConceptoId,
    int TipoPagoId,
    DateOnly FechaTransaccion,
    decimal Monto,
    string? NumeroTarjeta,
    string? Comentario) : IDatosTransaccion;

/// <summary>Resultado de la edición. <see cref="EstadoLimite"/> solo se informa para egresos.</summary>
public sealed record TransaccionActualizadaResponse(TransaccionResponse Transaccion, EstadoLimiteEgresos? EstadoLimite);

internal sealed class ActualizarTransaccionValidator(TimeProvider clock)
    : DatosTransaccionValidator<ActualizarTransaccionRequest>(clock, admiteTarjetaEnmascarada: true);

/// <summary>
/// Edita una transacción activa con las mismas reglas del registro: usuario activo, catálogos visibles y activos,
/// y período abierto tanto para la fecha original como para la nueva. Los totales, el balance, el resumen y las
/// consultas por período se calculan sobre las transacciones, así que reflejan el cambio de inmediato.
/// </summary>
internal sealed class ActualizarTransaccionHandler(
    TransaccionesDbContext db,
    IUsuariosApi usuarios,
    ICatalogosApi catalogos,
    ICierrePeriodoConsulta cierres,
    LimiteEgresosService limites,
    TimeProvider clock) : IHandler
{
    public async Task<Result<TransaccionActualizadaResponse>> HandleAsync(
        int id, ActualizarTransaccionRequest request, CancellationToken cancellationToken)
    {
        var transaccion = await db.Transacciones.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (transaccion is null)
        {
            return TransaccionesErrors.NoEncontrada(id);
        }

        var editable = transaccion.VerificarEditable();
        if (!editable.IsSuccess)
        {
            return editable.Error;
        }

        var usuario = await usuarios.ObtenerAsync(transaccion.UsuarioId, cancellationToken);
        if (usuario is null)
        {
            return TransaccionesErrors.UsuarioNoEncontrado(transaccion.UsuarioId);
        }

        if (!usuario.Activo)
        {
            return TransaccionesErrors.UsuarioInactivo(usuario.Nombre);
        }

        // No se puede sacar una transacción de un período cerrado ni moverla hacia uno.
        var errorPeriodo = await cierres.ValidarPeriodoAbiertoAsync(usuario.Id, transaccion.FechaTransaccion, cancellationToken)
            ?? await cierres.ValidarPeriodoAbiertoAsync(usuario.Id, request.FechaTransaccion, cancellationToken);
        if (errorPeriodo is not null)
        {
            return errorPeriodo;
        }

        // Como en el resto de catálogos, se conserva un valor que se desactivó después de registrarse,
        // pero un valor nuevo debe estar activo.
        var concepto = await catalogos.ObtenerConceptoAsync(request.Tipo, request.ConceptoId, cancellationToken);
        if (concepto is null || !concepto.EsVisiblePara(usuario.Id))
        {
            return TransaccionesErrors.ConceptoNoEncontrado(request.Tipo, request.ConceptoId);
        }

        var mismoConcepto = request.Tipo == transaccion.Tipo && request.ConceptoId == transaccion.ConceptoId;
        if (!concepto.Activo && !mismoConcepto)
        {
            return TransaccionesErrors.ConceptoInactivo(request.Tipo, concepto.Descripcion);
        }

        var tipoPago = await catalogos.ObtenerTipoPagoAsync(request.TipoPagoId, cancellationToken);
        if (tipoPago is null || !tipoPago.EsVisiblePara(usuario.Id))
        {
            return TransaccionesErrors.TipoPagoNoEncontrado(request.TipoPagoId);
        }

        if (!tipoPago.Activo && request.TipoPagoId != transaccion.TipoPagoId)
        {
            return TransaccionesErrors.TipoPagoInactivo(tipoPago.Descripcion);
        }

        var resultado = transaccion.Editar(
            request.Tipo,
            concepto.Id,
            tipoPago.Id,
            request.FechaTransaccion,
            request.Monto,
            request.NumeroTarjeta,
            request.Comentario,
            clock.AhoraUtc());
        if (!resultado.IsSuccess)
        {
            return resultado.Error;
        }

        await db.SaveChangesAsync(cancellationToken);

        var estadoLimite = transaccion.Tipo == TipoTransaccion.Egreso
            ? await limites.EvaluarAsync(usuario, transaccion.FechaTransaccion, cancellationToken)
            : null;

        return new TransaccionActualizadaResponse(
            TransaccionEnriquecedor.Mapear(transaccion, usuario.Nombre, concepto, tipoPago.Descripcion),
            estadoLimite);
    }
}

internal static class ActualizarTransaccionEndpoint
{
    public static void MapActualizarTransaccion(this IEndpointRouteBuilder transacciones) =>
        transacciones.MapPut("/{id:int}", async (int id, ActualizarTransaccionRequest request, ActualizarTransaccionHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<ActualizarTransaccionRequest>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
}
