using Finanzas.Modules.Usuarios.Domain;
using Finanzas.Modules.Usuarios.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Usuarios.Features;

internal sealed class ActualizarUsuarioHandler(UsuariosDbContext db) : IHandler
{
    public async Task<Result<UsuarioResponse>> HandleAsync(int id, GuardarUsuarioRequest request, CancellationToken cancellationToken)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (usuario is null)
        {
            return UsuarioQueries.NoEncontrado(id);
        }

        var cedula = DocumentoIdentidad.Normalizar(request.Cedula);
        if (await db.Usuarios.AnyAsync(u => u.Cedula == cedula && u.Id != id, cancellationToken))
        {
            return UsuarioQueries.CedulaDuplicada(cedula);
        }

        usuario.Actualizar(request.Nombre, request.Cedula, request.TipoPersona, request.LimiteEgresos, request.DiaCorte);
        await db.SaveChangesAsync(cancellationToken);

        return usuario.ToResponse();
    }
}

internal static class ActualizarUsuarioEndpoint
{
    public static void MapActualizarUsuario(this IEndpointRouteBuilder usuarios) =>
        usuarios.MapPut("/{id:int}", async (int id, GuardarUsuarioRequest request, ActualizarUsuarioHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<GuardarUsuarioRequest>();
}
