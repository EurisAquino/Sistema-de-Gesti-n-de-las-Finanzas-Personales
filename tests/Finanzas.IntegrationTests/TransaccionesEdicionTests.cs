using Finanzas.Modules.Catalogos.Features.Egresos;
using Finanzas.Modules.Cortes.Features.Shared;
using Finanzas.Modules.Transacciones.Contracts;
using Finanzas.Modules.Transacciones.Domain;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.Modules.Transacciones.Features.Shared;
using Finanzas.SharedKernel.Domain;
using Finanzas.SharedKernel.Web;
using Microsoft.AspNetCore.Http;

namespace Finanzas.IntegrationTests;

/// <summary>RF-04: edición de movimientos desde Transacciones (Admin) y Mis finanzas (cuenta propia).</summary>
public sealed class TransaccionesEdicionTests(FinanzasApiFactory factory)
{
    private static readonly DateOnly Junio2025 = new(2025, 6, 10);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Editar_actualiza_totales_resumen_limite_y_consultas_por_periodo()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(admin, limiteEgresos: 1_000m);
        var egreso = await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Egreso, 300m, Junio2025);
        await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Ingreso, 2_000m, Junio2025);

        // Se corrige el monto, el concepto y la fecha (pasa de junio a julio).
        var response = await admin.PutJsonAsync($"/api/transacciones/{egreso.Transaccion.Id}",
            Edicion(egreso.Transaccion) with { ConceptoId = Datos.EgresoCombustible, Monto = 950m, FechaTransaccion = new DateOnly(2025, 7, 2), Comentario = " Corregido " });

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        var editada = await response.LeerAsync<TransaccionActualizadaResponse>();
        editada.Transaccion.Should().BeEquivalentTo(new
        {
            egreso.Transaccion.Id,
            UsuarioId = usuario.Id,
            ConceptoId = Datos.EgresoCombustible,
            RenglonEgreso = "Combustible",
            Monto = 950m,
            FechaTransaccion = new DateOnly(2025, 7, 2),
            Comentario = "Corregido",
            Estado = EstadoTransaccion.Activa
        });
        // MySQL guarda microsegundos: la fecha de registro original se conserva salvo el último tick.
        editada.Transaccion.FechaRegistro.Should().BeCloseTo(egreso.Transaccion.FechaRegistro, TimeSpan.FromMilliseconds(1));
        editada.Transaccion.FechaModificacion.Should().NotBeNull();
        editada.EstadoLimite.Should().BeEquivalentTo(new { Nivel = NivelLimite.Alerta, TotalEgresos = 950m, PeriodoDesde = new DateOnly(2025, 7, 1) });

        var junio = await admin.GetJsonAsync<ConsultaTransaccionesResponse>($"/api/transacciones?usuarioId={usuario.Id}&desde=2025-06-01&hasta=2025-06-30");
        junio.TotalEgresos.Should().Be(0m);
        junio.TotalIngresos.Should().Be(2_000m);

        var resumen = await admin.GetJsonAsync<ResumenTransaccionesResponse>($"/api/transacciones/resumen?usuarioId={usuario.Id}&desde=2025-06-01&hasta=2025-07-31");
        resumen.Balance.Should().Be(1_050m);
        resumen.PorMes.Should().Equal(new ResumenMensual(2025, 6, 2_000m, 0m), new ResumenMensual(2025, 7, 0m, 950m));

        var limiteJunio = await admin.GetJsonAsync<EstadoLimiteEgresos>($"/api/transacciones/limite-egresos?usuarioId={usuario.Id}&fecha=2025-06-10");
        limiteJunio.TotalEgresos.Should().Be(0m);
    }

    [Fact]
    public async Task Editar_puede_cambiar_el_tipo_de_movimiento()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(admin);
        var registrada = await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Egreso, 500m, Junio2025);

        var response = await admin.PutJsonAsync($"/api/transacciones/{registrada.Transaccion.Id}",
            Edicion(registrada.Transaccion) with { Tipo = TipoTransaccion.Ingreso, ConceptoId = Datos.IngresoSalarioUnapec });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var editada = await response.LeerAsync<TransaccionActualizadaResponse>();
        editada.Transaccion.Should().BeEquivalentTo(new { Tipo = TipoTransaccion.Ingreso, Concepto = "Salario Base Unapec" });
        editada.EstadoLimite.Should().BeNull();
    }

    [Fact]
    public async Task La_tarjeta_enmascarada_se_conserva_y_una_nueva_se_enmascara()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(admin);
        var response = await Datos.RegistrarAsync(admin, usuario.Id, TipoTransaccion.Egreso, 50m, Junio2025, tarjeta: "4111 1111 1111 1111");
        var registrada = (await response.LeerAsync<TransaccionRegistradaResponse>()).Transaccion;
        var url = $"/api/transacciones/{registrada.Id}";

        var conservada = await admin.PutJsonAsync(url, Edicion(registrada) with { Monto = 75m });
        (await conservada.LeerAsync<TransaccionActualizadaResponse>()).Transaccion.NumeroTarjeta.Should().Be("**** **** **** 1111");

        var otroEnmascarado = await admin.PutJsonAsync(url, Edicion(registrada) with { NumeroTarjeta = "**** **** **** 9999" });
        otroEnmascarado.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await otroEnmascarado.CodigoAsync()).Should().Be("transacciones.tarjeta_enmascarada");

        var nueva = await admin.PutJsonAsync(url, Edicion(registrada) with { NumeroTarjeta = "5500-0000-0000-0004" });
        (await nueva.LeerAsync<TransaccionActualizadaResponse>()).Transaccion.NumeroTarjeta.Should().Be("**** **** **** 0004");

        var sinTarjeta = await admin.PutJsonAsync(url, Edicion(registrada) with { NumeroTarjeta = null });
        (await sinTarjeta.LeerAsync<TransaccionActualizadaResponse>()).Transaccion.NumeroTarjeta.Should().BeNull();
    }

    [Fact]
    public async Task Editar_aplica_las_validaciones_del_registro()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(admin);
        var registrada = (await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Egreso, 50m, Junio2025)).Transaccion;
        var url = $"/api/transacciones/{registrada.Id}";

        var invalida = await admin.PutJsonAsync(url, Edicion(registrada) with
        {
            Monto = 0,
            FechaTransaccion = DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            NumeroTarjeta = "4111 1111 1111 1112"
        });
        var conceptoInexistente = await admin.PutJsonAsync(url, Edicion(registrada) with { ConceptoId = 999_999 });
        var conUsuario = await admin.PutJsonAsync(url, new
        {
            tipo = "Egreso", usuarioId = usuario.Id, conceptoId = 1, tipoPagoId = 1, fechaTransaccion = "2025-06-10", monto = 10m
        });
        var inexistente = await admin.PutJsonAsync("/api/transacciones/999999999", Edicion(registrada));

        invalida.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await invalida.LeerAsync<HttpValidationProblemDetails>()).Errors.Keys.Should().BeEquivalentTo(["monto", "fechaTransaccion", "numeroTarjeta"]);
        conceptoInexistente.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        conUsuario.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        inexistente.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Una_transaccion_anulada_no_se_puede_editar()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(admin);
        var registrada = (await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Egreso, 50m, Junio2025)).Transaccion;
        (await admin.PatchAsync($"/api/transacciones/{registrada.Id}/anular", null, Ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await admin.PutJsonAsync($"/api/transacciones/{registrada.Id}", Edicion(registrada) with { Monto = 80m });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.CodigoAsync()).Should().Be("transacciones.anulada_no_editable");
        (await admin.GetJsonAsync<TransaccionResponse>($"/api/transacciones/{registrada.Id}")).Monto.Should().Be(50m);
    }

    [Fact]
    public async Task Un_periodo_cerrado_impide_editar_y_mover_transacciones_hacia_el()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(admin, diaCorte: 31);
        var enCerrado = (await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Egreso, 50m, Junio2025)).Transaccion;
        var enAbierto = (await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Egreso, 60m, new DateOnly(2025, 7, 5))).Transaccion;
        (await admin.PostJsonAsync("/api/cortes", new PeriodoCorteRequest(usuario.Id, 2025, 6))).StatusCode.Should().Be(HttpStatusCode.Created);

        var editarCerrada = await admin.PutJsonAsync($"/api/transacciones/{enCerrado.Id}", Edicion(enCerrado) with { FechaTransaccion = new DateOnly(2025, 7, 1) });
        var moverACerrado = await admin.PutJsonAsync($"/api/transacciones/{enAbierto.Id}", Edicion(enAbierto) with { FechaTransaccion = new DateOnly(2025, 6, 30) });
        var editarAbierta = await admin.PutJsonAsync($"/api/transacciones/{enAbierto.Id}", Edicion(enAbierto) with { Monto = 65m });

        (await editarCerrada.CodigoAsync()).Should().Be("transacciones.periodo_cerrado");
        (await moverACerrado.CodigoAsync()).Should().Be("transacciones.periodo_cerrado");
        editarAbierta.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Se_conserva_un_concepto_desactivado_pero_no_se_puede_elegir_uno_nuevo_inactivo()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(admin);
        var creado = await admin.PostJsonAsync("/api/catalogos/egresos",
            new GuardarEgresoRequest(TipoEgresoId: 1, RenglonEgresoId: Datos.RenglonComida, TipoPagoDefectoId: Datos.TipoPagoEfectivo, Datos.Unico("Colmado")));
        var egresoCatalogo = await creado.LeerAsync<EgresoResponse>();
        var conInactivo = (await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Egreso, 40m, Junio2025, egresoCatalogo.Id)).Transaccion;
        var otra = (await Datos.RegistrarOkAsync(admin, usuario.Id, TipoTransaccion.Egreso, 40m, Junio2025)).Transaccion;
        (await admin.PatchJsonAsync($"/api/catalogos/egresos/{egresoCatalogo.Id}/estado", new CambiarEstadoRequest(false))).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var conservar = await admin.PutJsonAsync($"/api/transacciones/{conInactivo.Id}", Edicion(conInactivo) with { Monto = 45m });
        var elegirInactivo = await admin.PutJsonAsync($"/api/transacciones/{otra.Id}", Edicion(otra) with { ConceptoId = egresoCatalogo.Id });

        conservar.StatusCode.Should().Be(HttpStatusCode.OK);
        (await elegirInactivo.CodigoAsync()).Should().Be("transacciones.concepto_inactivo");
    }

    [Fact]
    public async Task Una_cuenta_edita_su_transaccion_pero_no_una_ajena()
    {
        var admin = await factory.CrearClienteAdminAsync();
        var propia = await Escenarios.CuentaConUsuarioFinancieroAsync(factory, admin, limiteEgresos: 1_000m);
        var ajeno = await Datos.CrearUsuarioAsync(admin);
        var registradaPropia = (await Datos.RegistrarOkAsync(admin, propia.Usuario.Id, TipoTransaccion.Egreso, 100m, Junio2025)).Transaccion;
        var registradaAjena = (await Datos.RegistrarOkAsync(admin, ajeno.Id, TipoTransaccion.Egreso, 100m, Junio2025)).Transaccion;

        var editarPropia = await propia.Cliente.PutJsonAsync($"/api/me/transacciones/{registradaPropia.Id}", Edicion(registradaPropia) with { Monto = 850m });
        var editarAjena = await propia.Cliente.PutJsonAsync($"/api/me/transacciones/{registradaAjena.Id}", Edicion(registradaAjena) with { Monto = 1m });
        var conUsuarioId = await propia.Cliente.PutJsonAsync($"/api/me/transacciones/{registradaPropia.Id}", new
        {
            tipo = "Egreso", usuarioId = ajeno.Id, conceptoId = 1, tipoPagoId = 1, fechaTransaccion = "2025-06-10", monto = 10m
        });
        var administrativa = await propia.Cliente.PutJsonAsync($"/api/transacciones/{registradaPropia.Id}", Edicion(registradaPropia));

        editarPropia.StatusCode.Should().Be(HttpStatusCode.OK);
        (await editarPropia.LeerAsync<TransaccionActualizadaResponse>()).EstadoLimite!.Nivel.Should().Be(NivelLimite.Alerta);
        editarAjena.StatusCode.Should().Be(HttpStatusCode.NotFound);
        conUsuarioId.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        administrativa.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var resumen = await propia.Cliente.GetJsonAsync<ResumenTransaccionesResponse>("/api/me/transacciones/resumen?desde=2025-06-01&hasta=2025-06-30");
        resumen.TotalEgresos.Should().Be(850m);
        (await admin.GetJsonAsync<TransaccionResponse>($"/api/transacciones/{registradaAjena.Id}")).Monto.Should().Be(100m);
    }

    private static ActualizarTransaccionRequest Edicion(TransaccionResponse t) =>
        new(t.Tipo, t.ConceptoId, t.TipoPagoId, t.FechaTransaccion, t.Monto, t.NumeroTarjeta, t.Comentario);
}
