using Finanzas.Modules.Usuarios.Domain;
using Finanzas.Modules.Usuarios.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Usuarios.Features;

internal sealed class CrearUsuarioHandler(UsuariosDbContext db) : IHandler
{
    public async Task<Result<UsuarioResponse>> HandleAsync(GuardarUsuarioRequest request, CancellationToken cancellationToken)
    {
        var cedula = DocumentoIdentidad.Normalizar(request.Cedula);
        if (await db.Usuarios.AnyAsync(u => u.Cedula == cedula, cancellationToken))
        {
            return UsuarioQueries.CedulaDuplicada(cedula);
        }

        var usuario = Usuario.Crear(request.Nombre, request.Cedula, request.TipoPersona, request.LimiteEgresos, request.DiaCorte);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(cancellationToken);

        return usuario.ToResponse();
    }
}

internal static class CrearUsuarioEndpoint
{
    public static void MapCrearUsuario(this IEndpointRouteBuilder usuarios) =>
        usuarios.MapPost("/", async (GuardarUsuarioRequest request, HttpContext http, CrearUsuarioHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreated(http, r => r.Id))
            .WithRequestValidation<GuardarUsuarioRequest>();
}
