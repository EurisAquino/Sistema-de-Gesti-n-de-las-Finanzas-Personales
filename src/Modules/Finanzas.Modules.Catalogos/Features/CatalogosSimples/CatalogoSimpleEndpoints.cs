using Finanzas.Modules.Catalogos.Domain;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Catalogos.Features.CatalogosSimples;

internal static class CatalogoSimpleEndpoints
{
    /// <summary>Disponibles para cualquier cuenta autenticada; el handler aplica la propiedad de cada registro (404/403).</summary>
    public static void MapCatalogoSimple<T>(this IEndpointRouteBuilder catalogos, string ruta, string etiqueta)
        where T : CatalogoSimple, ICatalogoSimple<T>
    {
        var group = catalogos.MapGroup(ruta).WithTags(etiqueta);

        group.MapGet("/", async ([AsParameters] FiltroCatalogoRequest filtro, CatalogoSimpleHandler<T> handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.ListarAsync(filtro, ct)));

        group.MapGet("/{id:int}", async (int id, CatalogoSimpleHandler<T> handler, CancellationToken ct) =>
            (await handler.ObtenerAsync(id, ct)).ToOk());

        group.MapPost("/", async (GuardarCatalogoSimpleRequest request, HttpContext http, CatalogoSimpleHandler<T> handler, CancellationToken ct) =>
                (await handler.CrearAsync(request, ct)).ToCreated(http, r => r.Id))
            .WithRequestValidation<GuardarCatalogoSimpleRequest>();

        group.MapPut("/{id:int}", async (int id, GuardarCatalogoSimpleRequest request, CatalogoSimpleHandler<T> handler, CancellationToken ct) =>
                (await handler.ActualizarAsync(id, request, ct)).ToOk())
            .WithRequestValidation<GuardarCatalogoSimpleRequest>()
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPatch("/{id:int}/estado", async (int id, CambiarEstadoRequest request, CatalogoSimpleHandler<T> handler, CancellationToken ct) =>
                (await handler.CambiarEstadoAsync(id, request.Activo, ct)).ToNoContent())
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
