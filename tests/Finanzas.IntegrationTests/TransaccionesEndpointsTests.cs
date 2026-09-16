using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.SharedKernel.Domain;
using Microsoft.AspNetCore.Http;

namespace Finanzas.IntegrationTests;

public sealed class TransaccionesEndpointsTests(FinanzasApiFactory factory)
{
    private static readonly DateOnly Junio2025 = new(2025, 6, 10);

    [Fact]
    public async Task Registrar_egresos_que_superan_el_limite_devuelve_la_advertencia()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client, limiteEgresos: 1_000m);

        var primero = await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 700m, Junio2025);
        primero.EstadoLimite!.Nivel.Should().Be(NivelLimite.Normal);

        var segundo = await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 400m, Junio2025.AddDays(5));

        segundo.EstadoLimite.Should().BeEquivalentTo(new
        {
            Nivel = NivelLimite.Excedido,
            TotalEgresos = 1_100m,
            Disponible = -100m,
            PeriodoDesde = new DateOnly(2025, 6, 1),
            PeriodoHasta = new DateOnly(2025, 6, 30)
        });
    }

    [Fact]
    public async Task Un_ingreso_no_evalua_el_limite_de_egresos()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client, limiteEgresos: 100m);

        var ingreso = await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Ingreso, 5_000m, Junio2025);

        ingreso.EstadoLimite.Should().BeNull();
        ingreso.Transaccion.Concepto.Should().Be("Salario Base Unapec");
    }

    [Fact]
    public async Task La_tarjeta_se_guarda_enmascarada_y_una_invalida_es_rechazada()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client);

        var valida = await Datos.RegistrarAsync(client, usuario.Id, TipoTransaccion.Egreso, 50m, Junio2025, tarjeta: "4111 1111 1111 1111");
        (await valida.LeerAsync<TransaccionRegistradaResponse>()).Transaccion.NumeroTarjeta.Should().Be("**** **** **** 1111");

        var invalida = await Datos.RegistrarAsync(client, usuario.Id, TipoTransaccion.Egreso, 50m, Junio2025, tarjeta: "4111 1111 1111 1112");
        invalida.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await invalida.LeerAsync<HttpValidationProblemDetails>()).Errors.Should().ContainKey("numeroTarjeta");
    }

    [Fact]
    public async Task Una_fecha_futura_es_rechazada()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client);

        var response = await Datos.RegistrarAsync(client, usuario.Id, TipoTransaccion.Egreso, 50m, DateOnly.FromDateTime(DateTime.Today.AddDays(2)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task La_consulta_filtra_por_criterios_pagina_y_totaliza()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client);
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 1_200m, Junio2025, Datos.EgresoSupermercado);
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 800m, Junio2025, Datos.EgresoCombustible);
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Ingreso, 30_000m, Junio2025);

        var todas = await client.GetJsonAsync<ConsultaTransaccionesResponse>($"/api/transacciones?usuarioId={usuario.Id}&tamanoPagina=2");
        todas.TotalRegistros.Should().Be(3);
        todas.TotalPaginas.Should().Be(2);
        todas.Items.Should().HaveCount(2);
        todas.TotalIngresos.Should().Be(30_000m);
        todas.TotalEgresos.Should().Be(2_000m);

        var combustible = await client.GetJsonAsync<ConsultaTransaccionesResponse>(
            $"/api/transacciones?usuarioId={usuario.Id}&renglonEgresoId={Datos.RenglonCombustible}&desde=2025-06-01&hasta=2025-06-30");
        combustible.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Monto = 800m, RenglonEgreso = "Combustible" });
    }

    [Fact]
    public async Task Filtrar_por_concepto_sin_indicar_el_tipo_devuelve_400()
    {
        var client = await factory.CrearClienteAdminAsync();

        (await client.GetAsync("/api/transacciones?conceptoId=1", TestContext.Current.CancellationToken)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anular_excluye_la_transaccion_de_los_totales_y_no_se_puede_repetir()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client, limiteEgresos: 1_000m);
        var registrada = await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 900m, Junio2025);
        var url = $"/api/transacciones/{registrada.Transaccion.Id}";

        var ct = TestContext.Current.CancellationToken;
        (await client.PatchAsync($"{url}/anular", null, ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.PatchAsync($"{url}/anular", null, ct)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        (await client.GetJsonAsync<TransaccionResponse>(url)).Estado.Should().Be(EstadoTransaccion.Anulada);
        var limite = await client.GetJsonAsync<EstadoLimiteEgresos>($"/api/transacciones/limite-egresos?usuarioId={usuario.Id}&fecha=2025-06-10");
        limite.TotalEgresos.Should().Be(0m);
    }

    [Fact]
    public async Task El_resumen_agrupa_por_mes_y_por_renglon()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client);
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 300m, new DateOnly(2025, 5, 3), Datos.EgresoSupermercado);
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Egreso, 200m, new DateOnly(2025, 5, 20), Datos.EgresoSupermercado);
        await Datos.RegistrarOkAsync(client, usuario.Id, TipoTransaccion.Ingreso, 1_000m, new DateOnly(2025, 4, 30));

        var resumen = await client.GetJsonAsync<ResumenTransaccionesResponse>(
            $"/api/transacciones/resumen?usuarioId={usuario.Id}&desde=2025-04-01&hasta=2025-05-31");

        resumen.Balance.Should().Be(500m);
        resumen.PorMes.Should().Equal(new ResumenMensual(2025, 4, 1_000m, 0m), new ResumenMensual(2025, 5, 0m, 500m));
        resumen.EgresosPorRenglon.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Descripcion = "Comida", Total = 500m });
    }
}
