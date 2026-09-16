using Finanzas.Modules.Catalogos.Domain;
using Finanzas.Modules.Catalogos.Features.Shared;
using Finanzas.Modules.Catalogos.Infrastructure;
using Finanzas.SharedKernel.Handlers;
using Finanzas.SharedKernel.Results;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Catalogos.Features.Egresos;

internal sealed class CrearEgresoHandler(CatalogosDbContext db, AccesoCatalogos acceso) : IHandler
{
    public async Task<Result<EgresoResponse>> HandleAsync(GuardarEgresoRequest request, CancellationToken cancellationToken)
    {
        var propietario = await acceso.PropietarioParaNuevoAsync(cancellationToken);
        if (!propietario.IsSuccess)
        {
            return propietario.Error;
        }

        var errorReferencias = await db.ValidarReferenciasAsync(request, actual: null, propietario.Value.UsuarioId, cancellationToken);
        if (errorReferencias is not null)
        {
            return errorReferencias;
        }

        var descripcion = request.Descripcion.Trim();
        if (await db.Egresos.VisiblesPara(propietario.Value.UsuarioId).AnyAsync(e => e.Descripcion == descripcion, cancellationToken))
        {
            return EgresoQueries.Duplicado(descripcion);
        }

        var egreso = Egreso.Crear(request.TipoEgresoId, request.RenglonEgresoId, request.TipoPagoDefectoId, descripcion, propietario.Value, acceso.CuentaId);
        db.Egresos.Add(egreso);
        await db.SaveChangesAsync(cancellationToken);

        var creado = await db.Egresos.AsNoTracking()
            .Where(e => e.Id == egreso.Id)
            .Select(EgresoQueries.Proyeccion)
            .FirstAsync(cancellationToken);

        return await acceso.CompletarUnoAsync(creado, cancellationToken);
    }
}

internal static class CrearEgresoEndpoint
{
    public static void MapCrearEgreso(this IEndpointRouteBuilder egresos) =>
        egresos.MapPost("/", async (GuardarEgresoRequest request, HttpContext http, CrearEgresoHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreated(http, r => r.Id))
            .WithRequestValidation<GuardarEgresoRequest>();
}
