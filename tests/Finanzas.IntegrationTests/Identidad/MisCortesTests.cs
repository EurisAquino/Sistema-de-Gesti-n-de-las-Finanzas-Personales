using Finanzas.Modules.Cortes.Features;
using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.SharedKernel.Domain;

namespace Finanzas.IntegrationTests.Identidad;

/// <summary>Cada cuenta procesa sus cortes de forma individual; el administrador conserva la visión de todos.</summary>
public sealed class MisCortesTests(FinanzasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Un_usuario_simula_procesa_y_revierte_su_corte_sin_afectar_a_otros_usuarios()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var luis = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        await RegistrarAsync(ana.Cliente, TipoTransaccion.Ingreso, 2_000m, new DateOnly(2025, 6, 5));
        await RegistrarAsync(ana.Cliente, TipoTransaccion.Egreso, 400m, new DateOnly(2025, 6, 10));

        var simulacion = await ana.Cliente.GetJsonAsync<CorteResponse>("/api/me/cortes/simulacion?anio=2025&mes=6");
        simulacion.Should().BeEquivalentTo(new { Id = 0, UsuarioId = ana.Usuario.Id, TotalIngresos = 2_000m, TotalEgresos = 400m, BalanceAlCorte = 1_600m });

        var procesar = await ana.Cliente.PostJsonAsync("/api/me/cortes", new MiPeriodoCorteRequest(2025, 6));
        procesar.StatusCode.Should().Be(HttpStatusCode.Created);
        var corte = await procesar.LeerAsync<CorteResponse>();
        corte.Should().BeEquivalentTo(new { UsuarioId = ana.Usuario.Id, BalanceAlCorte = 1_600m, ProcesadoPorCuentaId = (Guid?)ana.Cuenta.Id, ProcesadoPor = ana.Cuenta.UserName });

        var proximo = await ana.Cliente.GetJsonAsync<ProximoCorteResponse>("/api/me/cortes/proximo");
        proximo.Should().BeEquivalentTo(new { Anio = 2025, Mes = 7 });

        // El corte de Ana no cierra el período de Luis ni aparece entre sus cortes.
        (await luis.Cliente.GetJsonAsync<ReporteCortesResponse>("/api/me/cortes")).CantidadCortes.Should().Be(0);
        (await RegistrarAsync(luis.Cliente, TipoTransaccion.Egreso, 50m, new DateOnly(2025, 6, 20))).StatusCode.Should().Be(HttpStatusCode.Created);
        (await RegistrarAsync(ana.Cliente, TipoTransaccion.Egreso, 50m, new DateOnly(2025, 6, 20))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        (await luis.Cliente.DeleteAsync($"/api/me/cortes/{corte.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ana.Cliente.DeleteAsync($"/api/me/cortes/{corte.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ana.Cliente.GetJsonAsync<ReporteCortesResponse>("/api/me/cortes")).CantidadCortes.Should().Be(0);
    }

    [Fact]
    public async Task El_administrador_ve_los_cortes_de_todos_los_usuarios_y_quien_los_proceso()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var luis = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);

        var corteAna = await (await ana.Cliente.PostJsonAsync("/api/me/cortes", new MiPeriodoCorteRequest(2025, 6))).LeerAsync<CorteResponse>();
        var corteLuis = await (await admin.PostJsonAsync("/api/cortes", new PeriodoCorteRequest(luis.Usuario.Id, 2025, 6))).LeerAsync<CorteResponse>();

        var general = await admin.GetJsonAsync<ReporteCortesResponse>("/api/cortes?desde=2025-06-01&hasta=2025-06-30");
        var soloAna = await admin.GetJsonAsync<ReporteCortesResponse>($"/api/cortes?usuarioId={ana.Usuario.Id}");

        general.Cortes.Should().Contain(c => c.Id == corteAna.Id && c.ProcesadoPor == ana.Cuenta.UserName)
            .And.Contain(c => c.Id == corteLuis.Id && c.ProcesadoPor == factory.AdminUserName);
        soloAna.Cortes.Should().ContainSingle().Which.Id.Should().Be(corteAna.Id);
    }

    [Fact]
    public async Task Procesar_un_corte_propio_valida_el_cuerpo_y_las_reglas_del_corte()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var ana = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var luis = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin);
        var sinVinculo = await Cuentas.CrearAsync(admin);
        var clienteSinVinculo = await factory.CrearClienteAutenticadoAsync(sinVinculo.UserName, sinVinculo.Password);

        var conUsuarioAjeno = await ana.Cliente.PostJsonAsync("/api/me/cortes", new { anio = 2025, mes = 6, usuarioId = luis.Usuario.Id });
        var futuro = await ana.Cliente.PostJsonAsync("/api/me/cortes", new MiPeriodoCorteRequest(DateTime.Today.Year + 1, 12));
        await ana.Cliente.PostJsonAsync("/api/me/cortes", new MiPeriodoCorteRequest(2025, 6));
        var duplicado = await ana.Cliente.PostJsonAsync("/api/me/cortes", new MiPeriodoCorteRequest(2025, 6));
        var sinCuentaVinculada = await clienteSinVinculo.PostJsonAsync("/api/me/cortes", new MiPeriodoCorteRequest(2025, 6));

        conUsuarioAjeno.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await luis.Cliente.GetJsonAsync<ReporteCortesResponse>("/api/me/cortes")).CantidadCortes.Should().Be(0);
        futuro.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await futuro.CodigoAsync()).Should().Be("cortes.periodo_no_finalizado");
        duplicado.StatusCode.Should().Be(HttpStatusCode.Conflict);
        sinCuentaVinculada.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static Task<HttpResponseMessage> RegistrarAsync(HttpClient cliente, TipoTransaccion tipo, decimal monto, DateOnly fecha) =>
        cliente.PostJsonAsync("/api/me/transacciones", new RegistrarMiTransaccionRequest(
            tipo,
            tipo == TipoTransaccion.Egreso ? Datos.EgresoSupermercado : Datos.IngresoSalarioUnapec,
            Datos.TipoPagoEfectivo,
            fecha,
            monto,
            NumeroTarjeta: null,
            Comentario: null));
}
