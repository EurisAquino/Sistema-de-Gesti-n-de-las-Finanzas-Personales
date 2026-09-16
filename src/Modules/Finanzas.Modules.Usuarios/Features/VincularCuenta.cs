using System.Text.Json.Serialization;
using FluentValidation;
using Finanzas.Modules.Identidad.Contracts;
using Finanzas.Modules.Usuarios.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Usuarios.Features;

/// <summary><c>CuentaId = null</c> desvincula la cuenta.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VincularCuentaRequest(Guid? CuentaId);

internal sealed class VincularCuentaValidator : AbstractValidator<VincularCuentaRequest>
{
    public VincularCuentaValidator() =>
        RuleFor(x => x.CuentaId)
            .Must(cuentaId => cuentaId != Guid.Empty).WithMessage("El identificador de la cuenta no es válido.");
}

/// <summary>Asigna la cuenta de acceso titular de un usuario financiero. Solo administradores.</summary>
internal sealed class VincularCuentaHandler(UsuariosDbContext db, ICuentasApi cuentas) : IHandler
{
    public async Task<Result<UsuarioResponse>> HandleAsync(int id, VincularCuentaRequest request, CancellationToken cancellationToken)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (usuario is null)
        {
            return UsuarioQueries.NoEncontrado(id);
        }

        if (usuario.CuentaId == request.CuentaId)
        {
            return usuario.ToResponse();
        }

        // Una cuenta puede ser titular de varios usuarios financieros: al iniciar sesión elige con cuál opera.
        if (request.CuentaId is { } cuentaId && await cuentas.ObtenerAsync(cuentaId, cancellationToken) is null)
        {
            return UsuarioQueries.CuentaInexistente;
        }

        var cuentaAnterior = usuario.CuentaId;
        usuario.VincularCuenta(request.CuentaId);
        await db.SaveChangesAsync(cancellationToken);

        if (cuentaAnterior is { } anterior)
        {
            await cuentas.RegistrarCambioUsuarioFinancieroAsync(anterior, usuario.Id, null, cancellationToken);
        }

        if (request.CuentaId is { } nueva)
        {
            await cuentas.RegistrarCambioUsuarioFinancieroAsync(nueva, null, usuario.Id, cancellationToken);
        }

        return usuario.ToResponse();
    }
}

internal static class VincularCuentaEndpoint
{
    public static void MapVincularCuenta(this IEndpointRouteBuilder usuarios) =>
        usuarios.MapPatch("/{id:int}/cuenta", async (int id, VincularCuentaRequest request, VincularCuentaHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<VincularCuentaRequest>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
}
