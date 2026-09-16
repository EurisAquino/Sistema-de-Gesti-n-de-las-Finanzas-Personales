using Finanzas.Modules.Catalogos.Features.CatalogosSimples;
using Finanzas.Modules.Catalogos.Features.Egresos;
using Finanzas.Modules.Catalogos.Features.Ingresos;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Web;

namespace Finanzas.IntegrationTests;

/// <summary>
/// Catálogos globales (administrador) y personales (cada cuenta): visibilidad, modificación, autoría,
/// ámbito de las descripciones y uso en transacciones.
/// </summary>
public sealed class CatalogosPropiedadTests(FinanzasApiFactory factory)
{
    private const string TiposPago = "/api/catalogos/tipos-pago";
    private static readonly DateOnly Junio2025 = new(2025, 6, 10);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Un_usuario_crea_un_catalogo_personal_que_las_demas_cuentas_no_ven_ni_modifican()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var luis = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);

        var crear = await ana.Cliente.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(Datos.Unico("Pago Ana")));

        crear.StatusCode.Should().Be(HttpStatusCode.Created);
        var creado = await crear.LeerAsync<CatalogoSimpleResponse>();
        creado.Autoria.Should().BeEquivalentTo(new
        {
            EsGlobal = false,
            Editable = true,
            PropietarioCuentaId = (Guid?)ana.Cuenta.Id,
            PropietarioUsuarioId = (int?)ana.Usuario.Id,
            CreadoPor = (string?)null,
            PropietarioUsuario = (string?)null
        });

        (await ana.Cliente.GetJsonAsync<List<CatalogoSimpleResponse>>(TiposPago)).Should().Contain(c => c.Id == creado.Id);
        (await luis.Cliente.GetJsonAsync<List<CatalogoSimpleResponse>>(TiposPago)).Should().NotContain(c => c.Id == creado.Id);
        (await luis.Cliente.GetAsync($"{TiposPago}/{creado.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await luis.Cliente.PutJsonAsync($"{TiposPago}/{creado.Id}", new GuardarCatalogoSimpleRequest("Robado")))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await luis.Cliente.PatchJsonAsync($"{TiposPago}/{creado.Id}/estado", new CambiarEstadoRequest(false)))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Los_catalogos_globales_son_visibles_para_todos_pero_de_solo_lectura_para_los_usuarios()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var global = await (await admin.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(Datos.Unico("Pago global")))).LeerAsync<CatalogoSimpleResponse>();

        var vistoPorAna = (await ana.Cliente.GetJsonAsync<List<CatalogoSimpleResponse>>($"{TiposPago}?alcance=Globales")).Single(c => c.Id == global.Id);
        var editar = await ana.Cliente.PutJsonAsync($"{TiposPago}/{global.Id}", new GuardarCatalogoSimpleRequest("Cambio"));
        var desactivar = await ana.Cliente.PatchJsonAsync($"{TiposPago}/{global.Id}/estado", new CambiarEstadoRequest(false));

        global.Autoria.EsGlobal.Should().BeTrue();
        vistoPorAna.Autoria.Should().BeEquivalentTo(new { EsGlobal = true, Editable = false, CreadoPor = (string?)null, CreadoPorCuentaId = (Guid?)null });
        editar.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await editar.CodigoAsync()).Should().Be("catalogos.solo_lectura");
        desactivar.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task El_administrador_ve_edita_y_sabe_quien_creo_los_catalogos_de_cada_usuario()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var luis = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var deAna = await (await ana.Cliente.PostJsonAsync("/api/catalogos/ingresos",
            new GuardarIngresoRequest(1, Datos.Unico("Freelance"), "Cliente A"))).LeerAsync<IngresoResponse>();
        await luis.Cliente.PostJsonAsync("/api/catalogos/ingresos", new GuardarIngresoRequest(1, Datos.Unico("Freelance"), "Cliente B"));

        var deAnaParaAdmin = await admin.GetJsonAsync<List<IngresoResponse>>($"/api/catalogos/ingresos?alcance=Personales&propietarioCuentaId={ana.Cuenta.Id}");

        deAnaParaAdmin.Should().ContainSingle().Which.Autoria.Should().BeEquivalentTo(new
        {
            EsGlobal = false,
            Editable = true,
            PropietarioCuentaId = (Guid?)ana.Cuenta.Id,
            Propietario = ana.Cuenta.UserName,
            PropietarioUsuarioId = (int?)ana.Usuario.Id,
            PropietarioUsuario = ana.Usuario.Nombre,
            CreadoPorCuentaId = (Guid?)ana.Cuenta.Id,
            CreadoPor = ana.Cuenta.UserName
        });
        (await admin.GetJsonAsync<List<IngresoResponse>>($"/api/catalogos/ingresos?propietarioUsuarioId={ana.Usuario.Id}"))
            .Should().ContainSingle().Which.Id.Should().Be(deAna.Id);

        var editado = await admin.PutJsonAsync($"/api/catalogos/ingresos/{deAna.Id}", new GuardarIngresoRequest(1, deAna.Descripcion, "Cliente corregido"));
        editado.StatusCode.Should().Be(HttpStatusCode.OK);
        (await admin.PatchJsonAsync($"/api/catalogos/ingresos/{deAna.Id}/estado", new CambiarEstadoRequest(false))).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var vistoPorAna = await ana.Cliente.GetJsonAsync<IngresoResponse>($"/api/catalogos/ingresos/{deAna.Id}");
        vistoPorAna.Should().BeEquivalentTo(new { Institucion = "Cliente corregido", Activo = false });
        vistoPorAna.Autoria.PropietarioCuentaId.Should().Be(ana.Cuenta.Id);
    }

    [Fact]
    public async Task Las_descripciones_se_validan_dentro_de_lo_que_ve_cada_cuenta()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var luis = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var descripcion = Datos.Unico("Pago compartido");
        var global = Datos.Unico("Pago global");
        (await admin.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(global))).StatusCode.Should().Be(HttpStatusCode.Created);

        (await ana.Cliente.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(descripcion))).StatusCode.Should().Be(HttpStatusCode.Created);
        (await luis.Cliente.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(descripcion))).StatusCode.Should().Be(HttpStatusCode.Created);
        (await ana.Cliente.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(descripcion))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ana.Cliente.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(global))).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Un_egreso_personal_solo_puede_referenciar_catalogos_globales_o_propios()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var luis = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var renglonLuis = await (await luis.Cliente.PostJsonAsync("/api/catalogos/renglones-egreso", new GuardarCatalogoSimpleRequest(Datos.Unico("Renglón")))).LeerAsync<CatalogoSimpleResponse>();
        var renglonAna = await (await ana.Cliente.PostJsonAsync("/api/catalogos/renglones-egreso", new GuardarCatalogoSimpleRequest(Datos.Unico("Renglón")))).LeerAsync<CatalogoSimpleResponse>();

        var conAjeno = await ana.Cliente.PostJsonAsync("/api/catalogos/egresos", new GuardarEgresoRequest(1, renglonLuis.Id, Datos.TipoPagoEfectivo, Datos.Unico("Egreso")));
        var conPropio = await ana.Cliente.PostJsonAsync("/api/catalogos/egresos", new GuardarEgresoRequest(1, renglonAna.Id, Datos.TipoPagoEfectivo, Datos.Unico("Egreso")));

        conAjeno.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await conAjeno.CodigoAsync()).Should().Be("catalogos.referencia_no_encontrada");
        conPropio.StatusCode.Should().Be(HttpStatusCode.Created);
        (await conPropio.LeerAsync<EgresoResponse>()).Should().BeEquivalentTo(new { RenglonEgresoId = renglonAna.Id, RenglonEgreso = renglonAna.Descripcion });
    }

    [Fact]
    public async Task Una_transaccion_solo_puede_usar_conceptos_visibles_para_el_titular_del_usuario_financiero()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var luis = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var egresoAna = await (await ana.Cliente.PostJsonAsync("/api/catalogos/egresos",
            new GuardarEgresoRequest(1, Datos.RenglonComida, Datos.TipoPagoEfectivo, Datos.Unico("Gimnasio")))).LeerAsync<EgresoResponse>();
        var registro = new RegistrarMiTransaccionRequest(TipoTransaccion.Egreso, egresoAna.Id, Datos.TipoPagoEfectivo, Junio2025, 75m, null, null);

        var propia = await ana.Cliente.PostJsonAsync("/api/me/transacciones", registro);
        var deLuis = await luis.Cliente.PostJsonAsync("/api/me/transacciones", registro);
        var adminParaLuis = await Datos.RegistrarAsync(admin, luis.Usuario.Id, TipoTransaccion.Egreso, 75m, Junio2025, egresoAna.Id);

        propia.StatusCode.Should().Be(HttpStatusCode.Created);
        deLuis.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await deLuis.CodigoAsync()).Should().Be("transacciones.concepto_no_encontrado");
        adminParaLuis.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }
}
