using System.Text.Json;
using System.Text.Json.Serialization;
using Finanzas.Modules.Transacciones.Features;
using Finanzas.Modules.Usuarios.Contracts;
using Finanzas.Modules.Usuarios.Features;
using Finanzas.SharedKernel.Domain;

namespace Finanzas.IntegrationTests.Infrastructure;

internal static class ApiTestExtensions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> PostJsonAsync<T>(this HttpClient client, string url, T body) =>
        client.PostAsJsonAsync(url, body, Json, Ct);

    public static Task<HttpResponseMessage> PutJsonAsync<T>(this HttpClient client, string url, T body) =>
        client.PutAsJsonAsync(url, body, Json, Ct);

    public static Task<HttpResponseMessage> PatchJsonAsync<T>(this HttpClient client, string url, T body) =>
        client.PatchAsJsonAsync(url, body, Json, Ct);

    public static async Task<T> LeerAsync<T>(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(Json, Ct) ?? throw new InvalidOperationException("Respuesta vacía.");

    public static async Task<T> GetJsonAsync<T>(this HttpClient client, string url) =>
        await client.GetFromJsonAsync<T>(url, Json, Ct) ?? throw new InvalidOperationException("Respuesta vacía.");
}

/// <summary>Datos de prueba únicos por test para que las pruebas en paralelo no interfieran entre sí.</summary>
internal static class Datos
{
    /// <summary>Identificadores sembrados por las migraciones de catálogos.</summary>
    public const int EgresoSupermercado = 1;
    public const int EgresoCombustible = 3;
    public const int IngresoSalarioUnapec = 1;
    public const int TipoPagoEfectivo = 1;
    public const int RenglonComida = 1;
    public const int RenglonCombustible = 2;

    public static string Unico(string prefijo) => $"{prefijo} {Guid.NewGuid():N}";

    public static string Cedula() => string.Concat(Enumerable.Range(0, 11).Select(_ => Random.Shared.Next(10)));

    public static async Task<UsuarioResponse> CrearUsuarioAsync(HttpClient client, decimal limiteEgresos = 0, int diaCorte = 31)
    {
        var response = await client.PostJsonAsync("/api/usuarios",
            new GuardarUsuarioRequest(Unico("Usuario"), Cedula(), TipoPersona.Fisica, limiteEgresos, diaCorte));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return await response.LeerAsync<UsuarioResponse>();
    }

    public static Task<HttpResponseMessage> RegistrarAsync(
        HttpClient client, int usuarioId, TipoTransaccion tipo, decimal monto, DateOnly fecha, int? conceptoId = null, string? tarjeta = null) =>
        client.PostJsonAsync("/api/transacciones", new RegistrarTransaccionRequest(
            tipo,
            usuarioId,
            conceptoId ?? (tipo == TipoTransaccion.Egreso ? EgresoSupermercado : IngresoSalarioUnapec),
            TipoPagoEfectivo,
            fecha,
            monto,
            tarjeta,
            Comentario: null));

    public static async Task<TransaccionRegistradaResponse> RegistrarOkAsync(
        HttpClient client, int usuarioId, TipoTransaccion tipo, decimal monto, DateOnly fecha, int? conceptoId = null)
    {
        var response = await RegistrarAsync(client, usuarioId, tipo, monto, fecha, conceptoId);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await response.LeerAsync<TransaccionRegistradaResponse>();
    }
}
