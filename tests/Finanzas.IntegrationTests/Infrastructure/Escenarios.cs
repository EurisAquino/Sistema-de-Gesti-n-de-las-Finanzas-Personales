using Finanzas.Modules.Usuarios.Features;

namespace Finanzas.IntegrationTests.Infrastructure;

/// <summary>Cuenta con sesión iniciada y su usuario financiero vinculado.</summary>
internal sealed record CuentaConFinanzas(HttpClient Cliente, CuentaCreada Cuenta, UsuarioResponse Usuario);

internal static class Escenarios
{
    public static async Task<CuentaConFinanzas> CuentaConUsuarioFinancieroAsync(FinanzasApiFactory factory, HttpClient admin, decimal limiteEgresos = 0)
    {
        var cuenta = await Cuentas.CrearAsync(admin);
        var usuario = await Datos.CrearUsuarioAsync(admin, limiteEgresos);

        (await admin.PatchJsonAsync($"/api/usuarios/{usuario.Id}/cuenta", new VincularCuentaRequest(cuenta.Id)))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var cliente = await factory.CrearClienteAutenticadoAsync(cuenta.UserName, cuenta.Password);
        return new CuentaConFinanzas(cliente, cuenta, usuario with { CuentaId = cuenta.Id });
    }
}
