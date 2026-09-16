using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Catalogos.Features.Ingresos;

internal static class IngresosEndpoints
{
    public static void MapIngresos(this IEndpointRouteBuilder catalogos)
    {
        var ingresos = catalogos.MapGroup("ingresos").WithTags("Ingresos");

        ingresos.MapConsultarIngresos();
        ingresos.MapCrearIngreso();
        ingresos.MapActualizarIngreso();
        ingresos.MapCambiarEstadoIngreso();
    }
}
