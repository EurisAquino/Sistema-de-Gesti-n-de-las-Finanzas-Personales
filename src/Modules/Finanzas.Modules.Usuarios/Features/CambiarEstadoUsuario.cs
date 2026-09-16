using Finanzas.Modules.Usuarios.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Usuarios.Features;

internal sealed class CambiarEstadoUsuarioHandler(UsuariosDbContext db) : IHandler
{
    public async Task<Result> HandleAsync(int id, bool activo, CancellationToken cancellationToken)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (usuario is null)
        {
            return UsuarioQueries.NoEncontrado(id);
        }

        usuario.CambiarEstado(activo);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

internal static class CambiarEstadoUsuarioEndpoint
{
    public static void MapCambiarEstadoUsuario(this IEndpointRouteBuilder usuarios) =>
        usuarios.MapPatch("/{id:int}/estado", async (int id, CambiarEstadoRequest request, CambiarEstadoUsuarioHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(id, request.Activo, ct)).ToNoContent());
}
