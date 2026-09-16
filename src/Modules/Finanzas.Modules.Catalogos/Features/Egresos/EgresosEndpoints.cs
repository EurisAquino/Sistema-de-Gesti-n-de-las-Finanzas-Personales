using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finanzas.Modules.Catalogos.Features.Egresos;

internal static class EgresosEndpoints
{
    public static void MapEgresos(this IEndpointRouteBuilder catalogos)
    {
        var egresos = catalogos.MapGroup("egresos").WithTags("Egresos");

        egresos.MapConsultarEgresos();
        egresos.MapCrearEgreso();
        egresos.MapActualizarEgreso();
        egresos.MapCambiarEstadoEgreso();
    }
}
