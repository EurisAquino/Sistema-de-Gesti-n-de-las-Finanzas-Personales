using System.Linq.Expressions;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.Modules.Usuarios.Domain;
using Finanzas.Modules.Usuarios.Features;
using Finanzas.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Usuarios.Infrastructure;

internal sealed class UsuariosApi(UsuariosDbContext db, UsuarioSesion sesion) : IUsuariosApi
{
    private static readonly Expression<Func<Usuario, UsuarioInfo>> Proyeccion =
        u => new UsuarioInfo(u.Id, u.Nombre, u.Cedula, u.LimiteEgresos, u.DiaCorte, u.Activo, u.CuentaId);

    public Task<UsuarioInfo?> ObtenerAsync(int id, CancellationToken cancellationToken) =>
        db.Usuarios.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(Proyeccion)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, UsuarioInfo>> ObtenerVariosAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<int, UsuarioInfo>();
        }

        return await db.Usuarios.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(Proyeccion)
            .ToDictionaryAsync(u => u.Id, cancellationToken);
    }

    public async Task<Result<UsuarioInfo>> ObtenerDeSesionAsync(CancellationToken cancellationToken)
    {
        var usuario = await sesion.ObtenerActivoAsync(cancellationToken);
        return usuario.IsSuccess
            ? new UsuarioInfo(usuario.Value.Id, usuario.Value.Nombre, usuario.Value.Cedula, usuario.Value.LimiteEgresos, usuario.Value.DiaCorte, usuario.Value.Activo, usuario.Value.CuentaId)
            : usuario.Error;
    }

    public async Task<IReadOnlyList<UsuarioInfo>> ListarActivosAsync(CancellationToken cancellationToken) =>
        await db.Usuarios.AsNoTracking()
            .Where(u => u.Activo)
            .OrderBy(u => u.Nombre)
            .Select(Proyeccion)
            .ToListAsync(cancellationToken);
}
