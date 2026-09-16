using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.Modules.Usuarios.Features;
using Microsoft.AspNetCore.Http;

namespace Finanzas.IntegrationTests;

public sealed class UsuariosEndpointsTests(FinanzasApiFactory factory)
{
    [Fact]
    public async Task Crear_un_usuario_normaliza_la_cedula()
    {
        var client = await factory.CrearClienteAdminAsync();
        var digitos = Datos.Cedula();
        var conGuiones = $"{digitos[..3]}-{digitos[3..10]}-{digitos[10]}";

        var response = await client.PostJsonAsync("/api/usuarios",
            new GuardarUsuarioRequest("Ana Pérez", conGuiones, TipoPersona.Fisica, 25_000m, 15));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await response.LeerAsync<UsuarioResponse>()).Cedula.Should().Be(digitos);
    }

    [Fact]
    public async Task Una_cedula_repetida_devuelve_conflicto()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client);

        var response = await client.PostJsonAsync("/api/usuarios",
            new GuardarUsuarioRequest("Otro nombre", usuario.Cedula, TipoPersona.Fisica, 0, 31));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Una_persona_juridica_con_cedula_de_11_digitos_es_rechazada()
    {
        var client = await factory.CrearClienteAdminAsync();

        var response = await client.PostJsonAsync("/api/usuarios",
            new GuardarUsuarioRequest("Empresa SRL", Datos.Cedula(), TipoPersona.Juridica, 0, 31));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.LeerAsync<HttpValidationProblemDetails>()).Errors.Should().ContainKey("cedula");
    }

    [Fact]
    public async Task Actualizar_y_buscar_un_usuario()
    {
        var client = await factory.CrearClienteAdminAsync();
        var usuario = await Datos.CrearUsuarioAsync(client);
        var nuevoNombre = Datos.Unico("Actualizado");

        var actualizar = await client.PutJsonAsync($"/api/usuarios/{usuario.Id}",
            new GuardarUsuarioRequest(nuevoNombre, usuario.Cedula, TipoPersona.Fisica, 50_000m, 20));
        actualizar.StatusCode.Should().Be(HttpStatusCode.OK);

        var encontrados = await client.GetJsonAsync<List<UsuarioResponse>>($"/api/usuarios?buscar={usuario.Cedula}");
        encontrados.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Nombre = nuevoNombre, LimiteEgresos = 50_000m, DiaCorte = 20 });
    }
}
