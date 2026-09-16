using System.Text.Json.Serialization;
using FluentValidation;
using Finanzas.Modules.Identidad.Contracts;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.Modules.Usuarios.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Security;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Usuarios.Features;

/// <param name="Usuarios">Usuarios financieros vinculados a la cuenta de la sesión.</param>
/// <param name="UsuarioActivoId">Usuario con el que opera la sesión, o <c>null</c> si aún no hay uno.</param>
/// <param name="SeleccionRequerida">La cuenta tiene varios usuarios y debe elegir uno antes de consultar sus datos.</param>
public sealed record MisUsuariosFinancierosResponse(IReadOnlyList<UsuarioResponse> Usuarios, int? UsuarioActivoId, bool SeleccionRequerida);

/// <summary>No acepta otros campos: la cuenta sale de la sesión.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SeleccionarUsuarioFinancieroRequest(int UsuarioId);

internal sealed class SeleccionarUsuarioFinancieroValidator : AbstractValidator<SeleccionarUsuarioFinancieroRequest>
{
    public SeleccionarUsuarioFinancieroValidator() =>
        RuleFor(x => x.UsuarioId).GreaterThan(0).WithMessage("Seleccione el usuario.");
}

/// <summary>
/// Resuelve el usuario financiero de la sesión. La elección guardada en la cookie solo se respeta mientras ese usuario
/// siga vinculado a la cuenta; si la cuenta tiene un único usuario, se usa sin necesidad de elegir.
/// </summary>
internal sealed class UsuarioSesion(UsuariosDbContext db, ICurrentUser currentUser)
{
    private MisUsuariosFinancierosResponse? _estado;

    public async Task<MisUsuariosFinancierosResponse> ConsultarAsync(CancellationToken cancellationToken)
    {
        if (_estado is not null)
        {
            return _estado;
        }

        var cuentaId = currentUser.UserId;
        var vinculados = await db.Usuarios.AsNoTracking()
            .Where(u => u.CuentaId == cuentaId)
            .OrderBy(u => u.Nombre)
            .Select(UsuarioQueries.Proyeccion)
            .ToListAsync(cancellationToken);

        var activo = vinculados.Count == 1
            ? vinculados[0]
            : vinculados.FirstOrDefault(u => u.Id == currentUser.UsuarioFinancieroId);

        return _estado = new MisUsuariosFinancierosResponse(vinculados, activo?.Id, SeleccionRequerida: activo is null && vinculados.Count > 1);
    }

    public async Task<Result<UsuarioResponse>> ObtenerActivoAsync(CancellationToken cancellationToken)
    {
        var estado = await ConsultarAsync(cancellationToken);
        if (estado.UsuarioActivoId is { } activoId)
        {
            return estado.Usuarios.First(u => u.Id == activoId);
        }

        return estado.SeleccionRequerida ? UsuariosContractErrors.SeleccionRequerida : UsuariosContractErrors.CuentaSinVincular;
    }
}

/// <summary>Usuario financiero de la cuenta autenticada. No recibe identificadores: sale de la sesión.</summary>
internal sealed class MiUsuarioFinancieroHandler(UsuarioSesion sesion, UsuariosDbContext db, ICurrentUser currentUser, ICuentasApi cuentas) : IHandler
{
    public Task<Result<UsuarioResponse>> ObtenerAsync(CancellationToken cancellationToken) => sesion.ObtenerActivoAsync(cancellationToken);

    public Task<MisUsuariosFinancierosResponse> ListarAsync(CancellationToken cancellationToken) => sesion.ConsultarAsync(cancellationToken);

    /// <summary>Elige el usuario con el que opera la sesión. Uno no vinculado a la cuenta responde igual que uno inexistente.</summary>
    public async Task<Result<UsuarioResponse>> SeleccionarAsync(SeleccionarUsuarioFinancieroRequest request, CancellationToken cancellationToken)
    {
        var cuentaId = currentUser.UserId;
        var usuario = await db.Usuarios.AsNoTracking()
            .Where(u => u.Id == request.UsuarioId && u.CuentaId == cuentaId)
            .Select(UsuarioQueries.Proyeccion)
            .FirstOrDefaultAsync(cancellationToken);

        if (usuario is null)
        {
            return UsuarioQueries.NoEncontrado(request.UsuarioId);
        }

        await cuentas.EstablecerUsuarioFinancieroDeSesionAsync(usuario.Id, cancellationToken);
        return usuario;
    }
}

internal static class MiUsuarioFinancieroEndpoint
{
    public static void MapMiUsuarioFinanciero(this IEndpointRouteBuilder me)
    {
        me.MapGet("/usuario-financiero", async (MiUsuarioFinancieroHandler handler, CancellationToken ct) => (await handler.ObtenerAsync(ct)).ToOk())
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        me.MapPost("/usuario-financiero", async (SeleccionarUsuarioFinancieroRequest request, MiUsuarioFinancieroHandler handler, CancellationToken ct) =>
                (await handler.SeleccionarAsync(request, ct)).ToOk())
            .WithRequestValidation<SeleccionarUsuarioFinancieroRequest>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        me.MapGet("/usuarios-financieros", async (MiUsuarioFinancieroHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.ListarAsync(ct)));
    }
}
