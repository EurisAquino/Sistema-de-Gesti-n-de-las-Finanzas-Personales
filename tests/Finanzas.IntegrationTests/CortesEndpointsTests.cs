using Finanzas.Modules.Cortes.Features;
using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.SharedKernel.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Finanzas.IntegrationTests;

public sealed class CortesEndpointsTests(FinanzasApiFactory factory)
{
    [Fact]
    public async Task Flujo_completo_de_cortes_mensuales()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client, diaCorte: 31);

        // Historial previo al primer corte: forma parte del balance inicial.
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Ingreso, 5_000m, new DateOnly(2024, 12, 20));
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Ingreso, 10_000m, new DateOnly(2025, 1, 15));
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 2_500m, new DateOnly(2025, 1, 20));
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 1_000m, new DateOnly(2025, 2, 10));

        var enero = await ProcesarAsync(client, usuario.Id, 2025, 1);
        enero.StatusCode.Should().Be(HttpStatusCode.Created);
        var corteEnero = await enero.LeerAsync<CorteResponse>();
        corteEnero.Should().BeEquivalentTo(new
        {
            FechaDesde = new DateOnly(2025, 1, 1),
            FechaCorte = new DateOnly(2025, 1, 31),
            BalanceInicial = 5_000m,
            TotalIngresos = 10_000m,
            TotalEgresos = 2_500m,
            BalanceAlCorte = 12_500m
        });

        (await ProcesarAsync(client, usuario.Id, 2025, 1)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        await EsperarCodigoAsync(ProcesarAsync(client, usuario.Id, 2025, 3), "cortes.fuera_de_secuencia");
        await EsperarCodigoAsync(
            Datos.RegistrarAsync(client, usuario.Id, TipoTransaccion.Egreso, 10m, new DateOnly(2025, 1, 25)),
            "transacciones.periodo_cerrado");

        var simulacion = await client.GetJsonAsync<CorteResponse>($"/api/cortes/simulacion?usuarioId={usuario.Id}&anio=2025&mes=2");
        simulacion.Should().BeEquivalentTo(new { Id = 0, BalanceInicial = 12_500m, TotalEgresos = 1_000m, BalanceAlCorte = 11_500m });

        var corteFebrero = await (await ProcesarAsync(client, usuario.Id, 2025, 2)).LeerAsync<CorteResponse>();
        corteFebrero.BalanceAlCorte.Should().Be(11_500m);

        var proximo = await client.GetJsonAsync<ProximoCorteResponse>($"/api/cortes/proximo?usuarioId={usuario.Id}");
        proximo.Should().BeEquivalentTo(new { Anio = 2025, Mes = 3, Disponible = true });

        var reporte = await client.GetJsonAsync<ReporteCortesResponse>($"/api/cortes?usuarioId={usuario.Id}&desde=2025-01-01&hasta=2025-12-31");
        reporte.CantidadCortes.Should().Be(2);
        reporte.TotalIngresos.Should().Be(10_000m);
        reporte.TotalEgresos.Should().Be(3_500m);

        var ct = TestContext.Current.CancellationToken;
        await EsperarCodigoAsync(client.DeleteAsync($"/api/cortes/{corteEnero.Id}", ct), "cortes.no_es_ultimo");
        (await client.DeleteAsync($"/api/cortes/{corteFebrero.Id}", ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetJsonAsync<ReporteCortesResponse>($"/api/cortes?usuarioId={usuario.Id}")).CantidadCortes.Should().Be(1);
    }

    [Fact]
    public async Task No_se_puede_procesar_un_periodo_que_no_ha_finalizado()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client);
        var proximoAnio = DateTime.Today.Year + 1;

        await EsperarCodigoAsync(ProcesarAsync(client, usuario.Id, proximoAnio, 1), "cortes.periodo_no_finalizado");
    }

    [Fact]
    public async Task El_proceso_por_lote_omite_usuarios_con_periodo_no_finalizado()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client);

        var response = await client.PostJsonAsync("/api/cortes/lote", new ProcesarLoteCortesRequest(DateTime.Today.Year + 1, 12));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var lote = await response.LeerAsync<ProcesarLoteCortesResponse>();
        lote.Procesados.Should().BeEmpty();
        lote.Omitidos.Should().Contain(o => o.UsuarioId == usuario.Id);
    }

    private static Task<HttpResponseMessage> ProcesarAsync(HttpClient client, int usuarioId, int anio, int mes) =>
        client.PostJsonAsync("/api/cortes", new PeriodoCorteRequest(usuarioId, anio, mes));

    private static async Task EsperarCodigoAsync(Task<HttpResponseMessage> solicitud, string codigo)
    {
        var response = await solicitud;
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.LeerAsync<ProblemDetails>()).Extensions["code"]!.ToString().Should().Be(codigo);
    }
}
