using Finanzas.Modules.Catalogos.Features.CatalogosSimples;
using Finanzas.Modules.Cortes.Features;
using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Identidad.Domain;
using Finanzas.SharedKernel.Web;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.Modules.Usuarios.Features;
using Finanzas.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.IntegrationTests.Identidad;

/// <summary>
/// Vínculo cuenta ↔ usuario financiero y consulta de las transacciones propias.
/// El usuario financiero siempre sale de la sesión; los recursos ajenos no se exponen (404) y la gestión sigue siendo de Admin (403).
/// </summary>
public sealed class MisFinanzasTests(FinanzasApiFactory factory)
{
    private static readonly DateOnly Junio2025 = new(2025, 6, 10);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Admin_vincula_una_cuenta_a_un_usuario_financiero_y_queda_auditado()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var usuario = await Datos.CrearUsuarioAsync(admin);

        var response = await admin.PatchJsonAsync($"/api/usuarios/{usuario.Id}/cuenta", new VincularCuentaRequest(cuenta.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.LeerAsync<UsuarioResponse>()).CuentaId.Should().Be(cuenta.Id);
        var auditoria = await factory.ConsultarIdentidadAsync(db => db.AuditLogs.AsNoTracking()
            .Where(l => l.TargetUserId == cuenta.Id && l.Action == AuditActions.UserFinanceLinkChanged)
            .ToListAsync(Ct));
        auditoria.Should().ContainSingle().Which.NewValue.Should().Contain($"\"{usuario.Id}\"");
    }

    [Fact]
    public async Task Una_cuenta_consulta_su_usuario_financiero()
    {
        var escenario = await EscenarioAsync();

        var propio = await escenario.Cliente.GetJsonAsync<UsuarioResponse>("/api/me/usuario-financiero");
        var vinculados = await escenario.Cliente.GetJsonAsync<MisUsuariosFinancierosResponse>("/api/me/usuarios-financieros");

        propio.Id.Should().Be(escenario.Propio.Id);
        // Con un único usuario vinculado no hace falta elegir: la sesión opera con él.
        vinculados.Should().BeEquivalentTo(new { UsuarioActivoId = (int?)escenario.Propio.Id, SeleccionRequerida = false });
        vinculados.Usuarios.Should().ContainSingle();
    }

    [Fact]
    public async Task Una_cuenta_solo_lista_sus_transacciones_aunque_envie_el_id_de_otro_usuario()
    {
        var escenario = await EscenarioAsync();

        var consulta = await escenario.Cliente.GetJsonAsync<ConsultaTransaccionesResponse>(
            $"/api/me/transacciones?usuarioId={escenario.Ajeno.Id}&tamanoPagina=50");

        consulta.TotalRegistros.Should().Be(2);
        consulta.Items.Should().OnlyContain(t => t.UsuarioId == escenario.Propio.Id);
        consulta.TotalEgresos.Should().Be(400m);
        consulta.TotalIngresos.Should().Be(2_000m);
    }

    [Fact]
    public async Task Una_transaccion_ajena_responde_404_y_una_propia_200()
    {
        var escenario = await EscenarioAsync();

        var ajena = await escenario.Cliente.GetAsync($"/api/me/transacciones/{escenario.TransaccionAjenaId}", Ct);
        var propia = await escenario.Cliente.GetAsync($"/api/me/transacciones/{escenario.TransaccionPropiaId}", Ct);

        ajena.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ajena.Content.ReadAsStringAsync(Ct)).Should().NotContain("999");
        propia.StatusCode.Should().Be(HttpStatusCode.OK);
        (await propia.LeerAsync<TransaccionResponse>()).UsuarioId.Should().Be(escenario.Propio.Id);
    }

    [Fact]
    public async Task El_resumen_y_el_limite_se_calculan_solo_con_los_datos_propios()
    {
        var escenario = await EscenarioAsync();

        var resumen = await escenario.Cliente.GetJsonAsync<ResumenTransaccionesResponse>(
            $"/api/me/transacciones/resumen?desde=2025-06-01&hasta=2025-06-30&usuarioId={escenario.Ajeno.Id}");
        var limite = await escenario.Cliente.GetJsonAsync<EstadoLimiteEgresos>(
            $"/api/me/transacciones/limite-egresos?fecha=2025-06-15&usuarioId={escenario.Ajeno.Id}");

        resumen.Should().BeEquivalentTo(new { TotalIngresos = 2_000m, TotalEgresos = 400m, Balance = 1_600m });
        limite.Should().BeEquivalentTo(new { Limite = 1_000m, TotalEgresos = 400m });
    }

    [Fact]
    public async Task Sin_vinculo_los_endpoints_propios_responden_404_con_un_codigo_estable()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var client = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);

        foreach (var url in new[] { "/api/me/usuario-financiero", "/api/me/transacciones", "/api/me/transacciones/resumen", "/api/me/transacciones/limite-egresos", "/api/me/transacciones/1" })
        {
            var response = await client.GetAsync(url, Ct);
            response.StatusCode.Should().Be(HttpStatusCode.NotFound, url);
            (await response.CodigoAsync()).Should().Be("usuarios.cuenta_sin_vincular", url);
        }
    }

    [Fact]
    public async Task Desvincular_retira_el_acceso_a_los_datos_financieros()
    {
        var escenario = await EscenarioAsync();

        var response = await escenario.Admin.PatchJsonAsync($"/api/usuarios/{escenario.Propio.Id}/cuenta", new VincularCuentaRequest(null));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.LeerAsync<UsuarioResponse>()).CuentaId.Should().BeNull();
        (await escenario.Cliente.GetAsync($"/api/me/transacciones/{escenario.TransaccionPropiaId}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task No_se_vincula_una_cuenta_inexistente_pero_si_una_que_ya_tiene_otro_usuario()
    {
        var escenario = await EscenarioAsync();

        var inexistente = await escenario.Admin.PatchJsonAsync($"/api/usuarios/{escenario.Ajeno.Id}/cuenta", new VincularCuentaRequest(Guid.NewGuid()));
        var conCamposExtra = await escenario.Admin.PatchJsonAsync($"/api/usuarios/{escenario.Ajeno.Id}/cuenta", new { cuentaId = (Guid?)null, limiteEgresos = 0 });
        var compartida = await escenario.Admin.PatchJsonAsync($"/api/usuarios/{escenario.Ajeno.Id}/cuenta", new VincularCuentaRequest(escenario.Cuenta.Id));

        inexistente.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await inexistente.CodigoAsync()).Should().Be("usuarios.cuenta_inexistente");
        conCamposExtra.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        compartida.StatusCode.Should().Be(HttpStatusCode.OK);
        (await compartida.LeerAsync<UsuarioResponse>()).CuentaId.Should().Be(escenario.Cuenta.Id);
    }

    [Fact]
    public async Task Un_user_no_puede_vincularse_datos_ni_usar_la_gestion_financiera_administrativa()
    {
        var escenario = await EscenarioAsync();
        var client = escenario.Cliente;

        (await client.PatchJsonAsync($"/api/usuarios/{escenario.Ajeno.Id}/cuenta", new VincularCuentaRequest(escenario.Cuenta.Id)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.GetAsync($"/api/transacciones?usuarioId={escenario.Propio.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.GetAsync($"/api/transacciones/{escenario.TransaccionPropiaId}", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Datos.RegistrarAsync(client, escenario.Propio.Id, TipoTransaccion.Egreso, 10m, Junio2025)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("/api/me/usuario-financiero")]
    [InlineData("/api/me/transacciones")]
    [InlineData("/api/me/cortes")]
    public async Task Sin_sesion_los_datos_propios_responden_401(string url) =>
        (await factory.CrearCliente().GetAsync(url, Ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Sin_sesion_no_se_puede_registrar_una_transaccion_propia() =>
        (await factory.CrearCliente().PostJsonAsync("/api/me/transacciones", MiEgreso(Junio2025)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Una_cuenta_registra_una_transaccion_propia()
    {
        var escenario = await EscenarioAsync();

        var response = await escenario.Cliente.PostJsonAsync("/api/me/transacciones", MiEgreso(Junio2025, 150m) with { NumeroTarjeta = "4111 1111 1111 1111" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var registrada = await response.LeerAsync<TransaccionRegistradaResponse>();
        registrada.Transaccion.UsuarioId.Should().Be(escenario.Propio.Id);
        registrada.Transaccion.NumeroTarjeta.Should().Be("**** **** **** 1111");
        registrada.EstadoLimite!.TotalEgresos.Should().Be(550m);
        response.Headers.Location!.OriginalString.Should().EndWith($"/api/me/transacciones/{registrada.Transaccion.Id}");
        (await escenario.Cliente.GetJsonAsync<ConsultaTransaccionesResponse>("/api/me/transacciones")).TotalRegistros.Should().Be(3);
    }

    [Fact]
    public async Task Registrar_indicando_otro_usuarioId_es_rechazado_y_no_afecta_al_otro_usuario()
    {
        var escenario = await EscenarioAsync();
        var sobrecarga = new
        {
            tipo = "Egreso",
            usuarioId = escenario.Ajeno.Id,
            conceptoId = Datos.EgresoSupermercado,
            tipoPagoId = Datos.TipoPagoEfectivo,
            fechaTransaccion = "2025-06-10",
            monto = 10m
        };

        (await escenario.Cliente.PostJsonAsync("/api/me/transacciones", sobrecarga)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await escenario.Admin.GetJsonAsync<ConsultaTransaccionesResponse>($"/api/transacciones?usuarioId={escenario.Ajeno.Id}"))
            .TotalRegistros.Should().Be(1);
    }

    [Fact]
    public async Task Registrar_aplica_las_validaciones_del_registro()
    {
        var escenario = await EscenarioAsync();

        var futura = await escenario.Cliente.PostJsonAsync("/api/me/transacciones", MiEgreso(DateOnly.FromDateTime(DateTime.Today.AddDays(2))));
        var conceptoInexistente = await escenario.Cliente.PostJsonAsync("/api/me/transacciones", MiEgreso(Junio2025) with { ConceptoId = 999_999 });

        futura.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        conceptoInexistente.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Una_cuenta_anula_su_transaccion_pero_no_una_ajena()
    {
        var escenario = await EscenarioAsync();

        var propia = await escenario.Cliente.PatchAsync($"/api/me/transacciones/{escenario.TransaccionPropiaId}/anular", null, Ct);
        var ajena = await escenario.Cliente.PatchAsync($"/api/me/transacciones/{escenario.TransaccionAjenaId}/anular", null, Ct);

        propia.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await escenario.Cliente.GetJsonAsync<TransaccionResponse>($"/api/me/transacciones/{escenario.TransaccionPropiaId}"))
            .Estado.Should().Be(EstadoTransaccion.Anulada);
        ajena.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await escenario.Admin.GetJsonAsync<TransaccionResponse>($"/api/transacciones/{escenario.TransaccionAjenaId}"))
            .Estado.Should().Be(EstadoTransaccion.Activa);
    }

    [Fact]
    public async Task Un_periodo_cerrado_impide_registrar_y_anular_transacciones_propias()
    {
        var escenario = await EscenarioAsync();
        await ProcesarCorteJunioAsync(escenario.Admin, escenario.Propio.Id);

        var registrar = await escenario.Cliente.PostJsonAsync("/api/me/transacciones", MiEgreso(new DateOnly(2025, 6, 20)));
        var anular = await escenario.Cliente.PatchAsync($"/api/me/transacciones/{escenario.TransaccionPropiaId}/anular", null, Ct);

        registrar.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await registrar.CodigoAsync()).Should().Be("transacciones.periodo_cerrado");
        anular.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Una_cuenta_ve_solo_sus_cortes_y_no_usa_los_endpoints_administrativos_de_cortes()
    {
        var escenario = await EscenarioAsync();
        var corteAjeno = await ProcesarCorteJunioAsync(escenario.Admin, escenario.Ajeno.Id);
        var cortePropio = await ProcesarCorteJunioAsync(escenario.Admin, escenario.Propio.Id);

        var reporte = await escenario.Cliente.GetJsonAsync<ReporteCortesResponse>($"/api/me/cortes?usuarioId={escenario.Ajeno.Id}");

        reporte.Cortes.Should().ContainSingle().Which.Should().BeEquivalentTo(new { cortePropio.Id, UsuarioId = escenario.Propio.Id, TotalEgresos = 400m });
        (await escenario.Cliente.GetAsync($"/api/me/cortes/{cortePropio.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await escenario.Cliente.GetAsync($"/api/me/cortes/{corteAjeno.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await escenario.Cliente.PostJsonAsync("/api/cortes", new PeriodoCorteRequest(escenario.Propio.Id, 2025, 7)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await escenario.Cliente.DeleteAsync($"/api/cortes/{cortePropio.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Una_cuenta_consulta_los_catalogos_y_crea_los_suyos_pero_no_modifica_los_globales()
    {
        var escenario = await EscenarioAsync();
        var client = escenario.Cliente;

        (await client.GetAsync("/api/catalogos/egresos", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync("/api/catalogos/ingresos", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync("/api/catalogos/tipos-pago", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.PostJsonAsync("/api/catalogos/tipos-pago", new GuardarCatalogoSimpleRequest(Datos.Unico("Pago"))))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        (await client.PatchJsonAsync($"/api/catalogos/egresos/{Datos.EgresoSupermercado}/estado", new CambiarEstadoRequest(false)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.PutJsonAsync($"/api/catalogos/ingresos/{Datos.IngresoSalarioUnapec}", new { tipoIngresoId = 1, descripcion = "X", institucion = "Y" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static RegistrarMiTransaccionRequest MiEgreso(DateOnly fecha, decimal monto = 50m) =>
        new(TipoTransaccion.Egreso, Datos.EgresoSupermercado, Datos.TipoPagoEfectivo, fecha, monto, NumeroTarjeta: null, Comentario: "Registrada por el titular");

    private static async Task<CorteResponse> ProcesarCorteJunioAsync(HttpClient admin, int usuarioId)
    {
        var response = await admin.PostJsonAsync("/api/cortes", new PeriodoCorteRequest(usuarioId, 2025, 6));
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await response.LeerAsync<CorteResponse>();
    }

    private async Task<Escenario> EscenarioAsync()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var cuenta = await Cuentas.CrearAsync(admin);
        var propio = await Datos.CrearUsuarioAsync(admin, limiteEgresos: 1_000m);
        var ajeno = await Datos.CrearUsuarioAsync(admin);

        var egresoPropio = await Datos.RegistrarOkAsync(admin, propio.Id, TipoTransaccion.Egreso, 400m, Junio2025);
        await Datos.RegistrarOkAsync(admin, propio.Id, TipoTransaccion.Ingreso, 2_000m, Junio2025);
        var egresoAjeno = await Datos.RegistrarOkAsync(admin, ajeno.Id, TipoTransaccion.Egreso, 999m, Junio2025);

        (await admin.PatchJsonAsync($"/api/usuarios/{propio.Id}/cuenta", new VincularCuentaRequest(cuenta.Id)))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var cliente = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);
        return new Escenario(admin, cliente, cuenta, propio, ajeno, egresoPropio.Transaccion.Id, egresoAjeno.Transaccion.Id);
    }

    private sealed record Escenario(
        HttpClient Admin,
        HttpClient Cliente,
        CuentaCreada Cuenta,
        UsuarioResponse Propio,
        UsuarioResponse Ajeno,
        int TransaccionPropiaId,
        int TransaccionAjenaId);
}
