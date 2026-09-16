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

namespace Finanzas.Modules.Catalogos.Features.Ingresos;

internal sealed class CrearIngresoHandler(CatalogosDbContext db, AccesoCatalogos acceso) : IHandler
{
    public async Task<Result<IngresoResponse>> HandleAsync(GuardarIngresoRequest request, CancellationToken cancellationToken)
    {
        var propietario = await acceso.PropietarioParaNuevoAsync(cancellationToken);
        if (!propietario.IsSuccess)
        {
            return propietario.Error;
        }

        var errorReferencia = await db.ValidarReferenciaAsync<TipoIngreso>(request.TipoIngresoId, idActual: null, propietario.Value.UsuarioId, cancellationToken);
        if (errorReferencia is not null)
        {
            return errorReferencia;
        }

        var descripcion = request.Descripcion.Trim();
        if (await db.Ingresos.VisiblesPara(propietario.Value.UsuarioId).AnyAsync(i => i.Descripcion == descripcion, cancellationToken))
        {
            return IngresoQueries.Duplicado(descripcion);
        }

        var ingreso = Ingreso.Crear(request.TipoIngresoId, descripcion, request.Institucion, propietario.Value, acceso.CuentaId);
        db.Ingresos.Add(ingreso);
        await db.SaveChangesAsync(cancellationToken);

        var creado = await db.Ingresos.AsNoTracking()
            .Where(i => i.Id == ingreso.Id)
            .Select(IngresoQueries.Proyeccion)
            .FirstAsync(cancellationToken);

        return await acceso.CompletarUnoAsync(creado, cancellationToken);
    }
}

internal static class CrearIngresoEndpoint
{
    public static void MapCrearIngreso(this IEndpointRouteBuilder ingresos) =>
        ingresos.MapPost("/", async (GuardarIngresoRequest request, HttpContext http, CrearIngresoHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreated(http, r => r.Id))
            .WithRequestValidation<GuardarIngresoRequest>();
}
