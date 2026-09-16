using Finanzas.Modules.Catalogos.Features.CatalogosSimples;
using Finanzas.Modules.Catalogos.Features.Egresos;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Usuarios.Features;
using Finanzas.SharedKernel.Domain;

namespace Finanzas.IntegrationTests.Identidad;

/// <summary>
/// Varios usuarios financieros vinculados a una misma cuenta de acceso: la sesión elige con cuál opera
/// y solo accede a los datos de ese usuario (transacciones, cortes y catálogos personales).
/// </summary>
public sealed class CuentaCompartidaTests(FinanzasApiFactory factory)
{
    private const string TiposPago = "/api/catalogos/tipos-pago";
    private const string SeleccionUrl = "/api/me/usuario-financiero";
    private static readonly DateOnly Junio2025 = new(2025, 6, 10);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Con_varios_usuarios_vinculados_la_sesion_debe_elegir_uno_antes_de_ver_datos()
    {
        var escenario = await EscenarioAsync();

        var estado = await escenario.Cliente.GetJsonAsync<MisUsuariosFinancierosResponse>("/api/me/usuarios-financieros");

        estado.SeleccionRequerida.Should().BeTrue();
        estado.UsuarioActivoId.Should().BeNull();
        estado.Usuarios.Select(u => u.Id).Should().BeEquivalentTo([escenario.Ana.Id, escenario.Luis.Id]);

        foreach (var url in new[] { SeleccionUrl, "/api/me/transacciones", "/api/me/transacciones/resumen", "/api/me/cortes" })
        {
            var response = await escenario.Cliente.GetAsync(url, Ct);
            response.StatusCode.Should().Be(HttpStatusCode.Conflict, url);
            (await response.CodigoAsync()).Should().Be("usuarios.seleccion_requerida", url);
        }

        (await escenario.Cliente.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(Datos.Unico("Pago"))))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Tras_elegir_un_usuario_solo_ve_y_modifica_sus_propios_datos()
    {
        var escenario = await EscenarioAsync();

        var elegido = await escenario.Cliente.PostJsonAsync(SeleccionUrl, new SeleccionarUsuarioFinancieroRequest(escenario.Ana.Id));

        elegido.StatusCode.Should().Be(HttpStatusCode.OK);
        (await elegido.LeerAsync<UsuarioResponse>()).Id.Should().Be(escenario.Ana.Id);
        (await escenario.Cliente.GetJsonAsync<MisUsuariosFinancierosResponse>("/api/me/usuarios-financieros"))
            .Should().BeEquivalentTo(new { UsuarioActivoId = (int?)escenario.Ana.Id, SeleccionRequerida = false });

        var consulta = await escenario.Cliente.GetJsonAsync<ConsultaTransaccionesResponse>($"/api/me/transacciones?usuarioId={escenario.Luis.Id}");
        consulta.Items.Should().ContainSingle().Which.Id.Should().Be(escenario.TransaccionAnaId);

        (await escenario.Cliente.GetAsync($"/api/me/transacciones/{escenario.TransaccionLuisId}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await escenario.Cliente.PatchAsync($"/api/me/transacciones/{escenario.TransaccionLuisId}/anular", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await escenario.Admin.GetJsonAsync<TransaccionResponse>($"/api/transacciones/{escenario.TransaccionLuisId}"))
            .Estado.Should().Be(EstadoTransaccion.Activa);

        var registro = await escenario.Cliente.PostJsonAsync("/api/me/transacciones",
            new RegistrarMiTransaccionRequest(TipoTransaccion.Egreso, Datos.EgresoSupermercado, Datos.TipoPagoEfectivo, Junio2025, 25m, null, null));
        registro.StatusCode.Should().Be(HttpStatusCode.Created);
        (await registro.LeerAsync<TransaccionRegistradaResponse>()).Transaccion.UsuarioId.Should().Be(escenario.Ana.Id);
    }

    [Fact]
    public async Task Cambiar_de_usuario_sin_cerrar_sesion_cambia_los_datos_visibles()
    {
        var escenario = await EscenarioAsync();
        await SeleccionarAsync(escenario.Cliente, escenario.Ana.Id);
        (await escenario.Cliente.GetJsonAsync<UsuarioResponse>(SeleccionUrl)).Id.Should().Be(escenario.Ana.Id);

        await SeleccionarAsync(escenario.Cliente, escenario.Luis.Id);

        (await escenario.Cliente.GetJsonAsync<UsuarioResponse>(SeleccionUrl)).Id.Should().Be(escenario.Luis.Id);
        (await escenario.Cliente.GetJsonAsync<ConsultaTransaccionesResponse>("/api/me/transacciones"))
            .Items.Should().ContainSingle().Which.Id.Should().Be(escenario.TransaccionLuisId);
    }

    [Fact]
    public async Task Al_iniciar_sesion_de_nuevo_hay_que_volver_a_elegir_el_usuario()
    {
        var escenario = await EscenarioAsync();
        await SeleccionarAsync(escenario.Cliente, escenario.Ana.Id);

        var nuevaSesion = await factory.CrearClienteAutenticadoAsync(escenario.Cuenta.UserName, escenario.Cuenta.Password);

        (await nuevaSesion.GetJsonAsync<MisUsuariosFinancierosResponse>("/api/me/usuarios-financieros")).SeleccionRequerida.Should().BeTrue();
    }

    [Fact]
    public async Task No_se_puede_elegir_un_usuario_que_no_esta_vinculado_a_la_cuenta()
    {
        var escenario = await EscenarioAsync();
        var otro = await Datos.CrearUsuarioAsync(escenario.Admin);

        var ajeno = await escenario.Cliente.PostJsonAsync(SeleccionUrl, new SeleccionarUsuarioFinancieroRequest(otro.Id));
        var conCamposExtra = await escenario.Cliente.PostJsonAsync(SeleccionUrl, new { usuarioId = escenario.Ana.Id, cuentaId = Guid.NewGuid() });

        ajeno.StatusCode.Should().Be(HttpStatusCode.NotFound);
        conCamposExtra.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await escenario.Cliente.GetJsonAsync<MisUsuariosFinancierosResponse>("/api/me/usuarios-financieros")).SeleccionRequerida.Should().BeTrue();
    }

    [Fact]
    public async Task Los_catalogos_personales_no_se_comparten_entre_usuarios_de_la_misma_cuenta()
    {
        var escenario = await EscenarioAsync();
        var descripcion = Datos.Unico("Pago");
        await SeleccionarAsync(escenario.Cliente, escenario.Ana.Id);
        var deAna = await (await escenario.Cliente.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(descripcion))).LeerAsync<CatalogoSimpleResponse>();
        var egresoAna = await (await escenario.Cliente.PostJsonAsync("/api/catalogos/egresos",
            new GuardarEgresoRequest(1, Datos.RenglonComida, Datos.TipoPagoEfectivo, Datos.Unico("Gimnasio")))).LeerAsync<EgresoResponse>();

        await SeleccionarAsync(escenario.Cliente, escenario.Luis.Id);

        deAna.Autoria.Should().BeEquivalentTo(new { EsGlobal = false, Editable = true, PropietarioUsuarioId = (int?)escenario.Ana.Id });
        (await escenario.Cliente.GetJsonAsync<List<CatalogoSimpleResponse>>(TiposPago)).Should().NotContain(c => c.Id == deAna.Id);
        (await escenario.Cliente.GetAsync($"{TiposPago}/{deAna.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await escenario.Cliente.PutJsonAsync($"{TiposPago}/{deAna.Id}", new GuardarCatalogoSimpleRequest("Cambio")))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        // La descripción es única por usuario: Luis puede crear la misma aunque comparta la cuenta con Ana.
        (await escenario.Cliente.PostJsonAsync(TiposPago, new GuardarCatalogoSimpleRequest(descripcion)))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var conEgresoDeAna = await escenario.Cliente.PostJsonAsync("/api/me/transacciones",
            new RegistrarMiTransaccionRequest(TipoTransaccion.Egreso, egresoAna.Id, Datos.TipoPagoEfectivo, Junio2025, 10m, null, null));
        conEgresoDeAna.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await conEgresoDeAna.CodigoAsync()).Should().Be("transacciones.concepto_no_encontrado");

        var vistoPorAdmin = await escenario.Admin.GetJsonAsync<List<CatalogoSimpleResponse>>($"{TiposPago}?propietarioUsuarioId={escenario.Ana.Id}");
        vistoPorAdmin.Should().ContainSingle().Which.Autoria.Should().BeEquivalentTo(new
        {
            Editable = true,
            PropietarioUsuario = escenario.Ana.Nombre,
            Propietario = escenario.Cuenta.UserName
        });
    }

    [Fact]
    public async Task Si_se_desvincula_el_usuario_elegido_la_sesion_pierde_acceso_a_sus_datos()
    {
        var escenario = await EscenarioAsync();
        await SeleccionarAsync(escenario.Cliente, escenario.Ana.Id);

        (await escenario.Admin.PatchJsonAsync($"/api/usuarios/{escenario.Ana.Id}/cuenta", new VincularCuentaRequest(null)))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await escenario.Cliente.GetAsync($"/api/me/transacciones/{escenario.TransaccionAnaId}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        // Con un único usuario vinculado, la sesión opera con él sin tener que elegir.
        (await escenario.Cliente.GetJsonAsync<UsuarioResponse>(SeleccionUrl)).Id.Should().Be(escenario.Luis.Id);
    }

    private static async Task SeleccionarAsync(HttpClient cliente, int usuarioId)
    {
        var response = await cliente.PostJsonAsync(SeleccionUrl, new SeleccionarUsuarioFinancieroRequest(usuarioId));
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    private async Task<Escenario> EscenarioAsync()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var ana = await Datos.CrearUsuarioAsync(admin);
        var luis = await Datos.CrearUsuarioAsync(admin);
        var transaccionAna = await Datos.RegistrarOkAsync(admin, ana.Id, TipoTransaccion.Egreso, 400m, Junio2025);
        var transaccionLuis = await Datos.RegistrarOkAsync(admin, luis.Id, TipoTransaccion.Egreso, 999m, Junio2025);

        foreach (var usuario in new[] { ana, luis })
        {
            (await admin.PatchJsonAsync($"/api/usuarios/{usuario.Id}/cuenta", new VincularCuentaRequest(cuenta.Id)))
                .StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var cliente = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);
        return new Escenario(admin, cliente, cuenta, ana, luis, transaccionAna.Transaccion.Id, transaccionLuis.Transaccion.Id);
    }

    private sealed record Escenario(
        HttpClient Admin,
        HttpClient Cliente,
        CuentaCreada Cuenta,
        UsuarioResponse Ana,
        UsuarioResponse Luis,
        int TransaccionAnaId,
        int TransaccionLuisId);
}
