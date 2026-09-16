using System.Text.Json.Serialization;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Transacciones.Infrastructure;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Transacciones.Features;

/// <summary>
/// Registro de una transacción propia. No incluye UsuarioId: se asigna el usuario financiero vinculado a la sesión,
/// y un campo adicional (p. ej. usuarioId) hace fallar la solicitud en lugar de ignorarse.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RegistrarMiTransaccionRequest(
    TipoTransaccion Tipo,
    int ConceptoId,
    int TipoPagoId,
    DateOnly FechaTransaccion,
    decimal Monto,
    string? NumeroTarjeta,
    string? Comentario) : IDatosTransaccion
{
    internal RegistrarTransaccionRequest ParaUsuario(int usuarioId) =>
        new(Tipo, usuarioId, ConceptoId, TipoPagoId, FechaTransaccion, Monto, NumeroTarjeta, Comentario);
}

internal sealed class RegistrarMiTransaccionValidator(TimeProvider clock) : DatosTransaccionValidator<RegistrarMiTransaccionRequest>(clock);

/// <summary>
/// Registro y anulación de transacciones propias. Resuelve el usuario financiero de la sesión, verifica la propiedad
/// y delega en los casos de uso administrativos, que aplican las mismas reglas (período cerrado, catálogos activos, límite).
/// </summary>
internal sealed class GestionarMisTransaccionesHandler(
    IUsuariosApi usuarios,
    TransaccionesDbContext db,
    RegistrarTransaccionHandler registrar,
    AnularTransaccionHandler anular) : IHandler
{
    public async Task<Result<TransaccionRegistradaResponse>> RegistrarAsync(RegistrarMiTransaccionRequest request, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        return usuario.IsSuccess
            ? await registrar.HandleAsync(request.ParaUsuario(usuario.Value.Id), cancellationToken)
            : usuario.Error;
    }

    public async Task<Result> AnularAsync(int id, CancellationToken cancellationToken)
    {
        var usuario = await usuarios.ObtenerDeSesionAsync(cancellationToken);
        if (!usuario.IsSuccess)
        {
            return usuario.Error;
        }

        // Una transacción ajena (de otro usuario, aunque comparta la cuenta) responde igual que una inexistente.
        if (!await db.Transacciones.AnyAsync(t => t.Id == id && t.UsuarioId == usuario.Value.Id, cancellationToken))
        {
            return TransaccionesErrors.NoEncontrada(id);
        }

        return await anular.HandleAsync(id, cancellationToken);
    }
}

internal static class GestionarMisTransaccionesEndpoints
{
    public static void MapGestionarMisTransacciones(this IEndpointRouteBuilder mias)
    {
        mias.MapPost("/", async (RegistrarMiTransaccionRequest request, HttpContext http, GestionarMisTransaccionesHandler handler, CancellationToken ct) =>
                (await handler.RegistrarAsync(request, ct)).ToCreated(http, r => r.Transaccion.Id))
            .WithRequestValidation<RegistrarMiTransaccionRequest>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        mias.MapPatch("/{id:int}/anular", async (int id, GestionarMisTransaccionesHandler handler, CancellationToken ct) =>
                (await handler.AnularAsync(id, ct)).ToNoContent())
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }
}
