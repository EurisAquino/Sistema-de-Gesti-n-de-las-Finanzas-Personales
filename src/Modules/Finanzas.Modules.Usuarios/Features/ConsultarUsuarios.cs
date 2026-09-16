using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.Modules.Usuarios.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Usuarios.Features;

public sealed record FiltroUsuariosRequest(string? Buscar, bool? Activo, TipoPersona? TipoPersona);

internal sealed class ConsultarUsuariosHandler(UsuariosDbContext db) : IHandler
{
    public async Task<IReadOnlyList<UsuarioResponse>> ListarAsync(FiltroUsuariosRequest filtro, CancellationToken cancellationToken)
    {
        var query = db.Usuarios.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            var digitos = string.Concat(texto.Where(char.IsAsciiDigit));
            query = digitos.Length > 0
                ? query.Where(u => u.Nombre.Contains(texto) || u.Cedula.Contains(digitos))
                : query.Where(u => u.Nombre.Contains(texto));
        }

        if (filtro.Activo is { } activo)
        {
            query = query.Where(u => u.Activo == activo);
        }

        if (filtro.TipoPersona is { } tipoPersona)
        {
            query = query.Where(u => u.TipoPersona == tipoPersona);
        }

        return await query.OrderBy(u => u.Nombre).Select(UsuarioQueries.Proyeccion).ToListAsync(cancellationToken);
    }

    public async Task<Result<UsuarioResponse>> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var usuario = await db.Usuarios.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(UsuarioQueries.Proyeccion)
            .FirstOrDefaultAsync(cancellationToken);

        return usuario is null ? UsuarioQueries.NoEncontrado(id) : usuario;
    }
}

internal static class ConsultarUsuariosEndpoints
{
    public static void MapConsultarUsuarios(this IEndpointRouteBuilder usuarios)
    {
        usuarios.MapGet("/", async ([AsParameters] FiltroUsuariosRequest filtro, ConsultarUsuariosHandler handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.ListarAsync(filtro, ct)));

        usuarios.MapGet("/{id:int}", async (int id, ConsultarUsuariosHandler handler, CancellationToken ct) =>
            (await handler.ObtenerAsync(id, ct)).ToOk());
    }
}
