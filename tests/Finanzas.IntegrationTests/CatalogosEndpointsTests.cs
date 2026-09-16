using Finanzas.Modules.Catalogos.Features.CatalogosSimples;
using Finanzas.Modules.Catalogos.Features.Egresos;
using Finanzas.Modules.Catalogos.Features.Ingresos;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Finanzas.IntegrationTests;

public sealed class CatalogosEndpointsTests(FinanzasApiFactory factory)
{
    private const string TiposPago = "/api/catalogos/tipos-pago";

    [Fact]
    public async Task Crear_consultar_y_desactivar_un_tipo_de_pago()
    {
        var client = await factory.CrearClienteAdminAsync();

        var crear = await client.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(Datos.Unico("Pago móvil")));
        crear.StatusCode.Should().Be(HttpStatusCode.Created);
        var creado = await crear.LeerAsync<CatalogoSimpleResponse>();
        crear.Headers.Location!.OriginalString.Should().EndWith($"{TiposPago}/{creado.Id}");

        var desactivar = await client.PatchJsonAsync($"{TiposPago}/{creado.Id}/estado", new CambiarEstadoRequest(false));
        desactivar.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var inactivos = await client.GetJsonAsync<List<CatalogoSimpleResponse>>($"{TiposPago}?activo=false");
        inactivos.Should().ContainSingle(t => t.Id == creado.Id).Which.Activo.Should().BeFalse();
    }

    [Fact]
    public async Task Una_descripcion_duplicada_devuelve_conflicto()
    {
        var client = await factory.CrearClienteAdminAsync();
        var request = new GuardarCatalogoSimpleRequest(Datos.Unico("Renglón"));

        (await client.PostJsonAsync("/api/catalogos/renglones-egreso", request)).StatusCode.Should().Be(HttpStatusCode.Created);
        var duplicado = await client.PostJsonAsync("/api/catalogos/renglones-egreso", request);

        duplicado.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await duplicado.LeerAsync<ProblemDetails>()).Extensions["code"]!.ToString().Should().Be("catalogos.descripcion_duplicada");
    }

    [Fact]
    public async Task Una_descripcion_vacia_devuelve_errores_de_validacion()
    {
        var client = await factory.CrearClienteAdminAsync();

        var response = await client.PostJsonAsync("/api/catalogos/tipos-egreso", new GuardarCatalogoSimpleRequest(""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.LeerAsync<HttpValidationProblemDetails>()).Errors.Should().ContainKey("descripcion");
    }

    [Fact]
    public async Task Consultar_un_catalogo_inexistente_devuelve_404()
    {
        var client = await factory.CrearClienteAdminAsync();

        (await client.GetAsync("/api/catalogos/tipos-ingreso/999999", TestContext.Current.CancellationToken)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Crear_un_egreso_devuelve_las_descripciones_de_sus_referencias()
    {
        var client = await factory.CrearClienteAdminAsync();

        var response = await client.PostJsonAsync("/api/catalogos/egresos",
            new GuardarEgresoRequest(TipoEgresoId: 1, RenglonEgresoId: Datos.RenglonComida, TipoPagoDefectoId: Datos.TipoPagoEfectivo, Datos.Unico("Colmado")));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var egreso = await response.LeerAsync<EgresoResponse>();
        egreso.TipoEgreso.Should().Be("Gasto");
        egreso.RenglonEgreso.Should().Be("Comida");
        egreso.TipoPagoDefecto.Should().Be("Efectivo");
    }

    [Fact]
    public async Task Crear_un_egreso_con_referencias_inexistentes_devuelve_422()
    {
        var client = await factory.CrearClienteAdminAsync();

        var response = await client.PostJsonAsync("/api/catalogos/egresos",
            new GuardarEgresoRequest(TipoEgresoId: 999999, RenglonEgresoId: 1, TipoPagoDefectoId: 1, Datos.Unico("Egreso")));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Actualizar_un_ingreso_modifica_la_institucion()
    {
        var client = await factory.CrearClienteAdminAsync();
        var creado = await (await client.PostJsonAsync("/api/catalogos/ingresos",
            new GuardarIngresoRequest(1, Datos.Unico("Salario"), "Empresa A"))).LeerAsync<IngresoResponse>();

        var response = await client.PutJsonAsync($"/api/catalogos/ingresos/{creado.Id}",
            new GuardarIngresoRequest(1, creado.Descripcion, "Empresa B"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.LeerAsync<IngresoResponse>()).Institucion.Should().Be("Empresa B");
    }
}
