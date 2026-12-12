using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Andina.Ventas.Web.Servicios;

public sealed class ApiVentas(HttpClient http) : IApiVentas
{
    public Task<RespuestaApi<SesionUsuario>> EntrarAsync(string usuario, string clave, CancellationToken ct = default) =>
        EnviarAsync<SesionUsuario>("api/sesion", new { usuario, clave }, ct);

    public Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default) =>
        ListaAsync<Cliente>("api/clientes", ct);

    public Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default) =>
        ListaAsync<Producto>("api/productos", ct);

    public Task<Precio?> PrecioAsync(string producto, string lista, CancellationToken ct = default) =>
        BuscarAsync<Precio>($"api/precios?producto={Escapar(producto)}&lista={Escapar(lista)}", ct);

    public Task<IReadOnlyList<PedidoResumen>> PedidosAsync(CancellationToken ct = default) =>
        ListaAsync<PedidoResumen>("api/pedidos", ct);

    public Task<IReadOnlyList<FacturaResumen>> FacturasAsync(CancellationToken ct = default) =>
        ListaAsync<FacturaResumen>("api/facturas", ct);

    public Task<PedidoDetalle?> PedidoAsync(string numero, CancellationToken ct = default) =>
        BuscarAsync<PedidoDetalle>($"api/pedidos/{Escapar(numero)}", ct);

    public Task<FacturaDetalle?> FacturaAsync(string numero, CancellationToken ct = default) =>
        BuscarAsync<FacturaDetalle>($"api/facturas/{Escapar(numero)}", ct);

    public Task<RespuestaApi<CalculoPedido>> CalcularPedidoAsync(PeticionPedido peticion, CancellationToken ct = default) =>
        EnviarAsync<CalculoPedido>("api/pedidos/calcular", peticion, ct);

    public Task<RespuestaApi<PedidoCreado>> CrearPedidoAsync(PeticionPedido peticion, CancellationToken ct = default) =>
        EnviarAsync<PedidoCreado>("api/pedidos", peticion, ct);

    public Task<RespuestaApi<FacturaCreada>> FacturarAsync(string numeroPedido, CancellationToken ct = default) =>
        EnviarAsync<FacturaCreada>($"api/pedidos/{Escapar(numeroPedido)}/factura", null, ct);

    public Task<RespuestaApi<EntregaCreada>> EntregarAsync(string numeroPedido, CancellationToken ct = default) =>
        EnviarAsync<EntregaCreada>($"api/pedidos/{Escapar(numeroPedido)}/entrega", null, ct);

    static string Escapar(string valor) => Uri.EscapeDataString(valor);

    async Task<IReadOnlyList<T>> ListaAsync<T>(string ruta, CancellationToken ct) =>
        await http.GetFromJsonAsync<List<T>>(ruta, ct) ?? [];

    async Task<T?> BuscarAsync<T>(string ruta, CancellationToken ct) where T : class
    {
        using var respuesta = await http.GetAsync(ruta, ct);
        if (respuesta.StatusCode == HttpStatusCode.NotFound) return null;
        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadFromJsonAsync<T>(ct);
    }

    async Task<RespuestaApi<T>> EnviarAsync<T>(string ruta, object? cuerpo, CancellationToken ct) where T : class
    {
        try
        {
            using var respuesta = cuerpo is null
                ? await http.PostAsync(ruta, null, ct)
                : await http.PostAsJsonAsync(ruta, cuerpo, ct);

            return respuesta.IsSuccessStatusCode
                ? new(await respuesta.Content.ReadFromJsonAsync<T>(ct), null)
                : new(null, await MensajeAsync(respuesta, ct), respuesta.StatusCode == HttpStatusCode.Conflict);
        }
        catch (HttpRequestException)
        {
            return new(null, "No se pudo contactar el API");
        }
    }

    /// Los errores del contrato traen { "error": "mensaje" }.
    static async Task<string> MensajeAsync(HttpResponseMessage respuesta, CancellationToken ct)
    {
        try
        {
            if (await respuesta.Content.ReadFromJsonAsync<CuerpoError>(ct) is { Error: { } mensaje }) return mensaje;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            // Un 500 sin el cuerpo del contrato cae en el mensaje genérico.
        }

        return $"El API respondió con el error {(int)respuesta.StatusCode}";
    }

    sealed record CuerpoError(string? Error);
}
