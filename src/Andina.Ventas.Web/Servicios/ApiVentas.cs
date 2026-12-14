using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Andina.Ventas.Web.Servicios;

/// IApiVentas sobre HttpClient; la dirección base sale de Api:Url.
public sealed class ApiVentas(HttpClient http) : IApiVentas
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    sealed record Credenciales(string Usuario, string Clave);
    sealed record ErrorApi(string? Error);

    public Task<RespuestaApi<SesionApi>> IniciarSesionAsync(string usuario, string clave, CancellationToken ct = default) =>
        PostAsync<SesionApi>("api/sesion", new Credenciales(usuario, clave), ct);

    public Task<RespuestaApi<IReadOnlyList<ClienteApi>>> ClientesAsync(CancellationToken ct = default) =>
        GetAsync<IReadOnlyList<ClienteApi>>("api/clientes", ct);

    public Task<RespuestaApi<ClienteApi>> ClienteAsync(string codigo, CancellationToken ct = default) =>
        GetAsync<ClienteApi>($"api/clientes/{E(codigo)}", ct);

    public Task<RespuestaApi<IReadOnlyList<ProductoApi>>> ProductosAsync(CancellationToken ct = default) =>
        GetAsync<IReadOnlyList<ProductoApi>>("api/productos", ct);

    public Task<RespuestaApi<ProductoApi>> ProductoAsync(string codigo, CancellationToken ct = default) =>
        GetAsync<ProductoApi>($"api/productos/{E(codigo)}", ct);

    public Task<RespuestaApi<PrecioApi>> PrecioAsync(string producto, string lista, CancellationToken ct = default) =>
        GetAsync<PrecioApi>($"api/precios?producto={E(producto)}&lista={E(lista)}", ct);

    public Task<RespuestaApi<IReadOnlyList<PedidoResumenApi>>> PedidosAsync(CancellationToken ct = default) =>
        GetAsync<IReadOnlyList<PedidoResumenApi>>("api/pedidos", ct);

    public Task<RespuestaApi<PedidoDetalleApi>> PedidoAsync(string numero, CancellationToken ct = default) =>
        GetAsync<PedidoDetalleApi>($"api/pedidos/{E(numero)}", ct);

    public Task<RespuestaApi<PedidoCreadoApi>> CrearPedidoAsync(NuevoPedidoApi pedido, CancellationToken ct = default) =>
        PostAsync<PedidoCreadoApi>("api/pedidos", pedido, ct);

    public Task<RespuestaApi<CalculoApi>> CalcularPedidoAsync(NuevoPedidoApi pedido, CancellationToken ct = default) =>
        PostAsync<CalculoApi>("api/pedidos/calcular", pedido, ct);

    public Task<RespuestaApi<EntregaApi>> EntregarAsync(string numero, CancellationToken ct = default) =>
        PostAsync<EntregaApi>($"api/pedidos/{E(numero)}/entrega", null, ct);

    public Task<RespuestaApi<FacturaCreadaApi>> FacturarAsync(string numero, CancellationToken ct = default) =>
        PostAsync<FacturaCreadaApi>($"api/pedidos/{E(numero)}/factura", null, ct);

    public Task<RespuestaApi<IReadOnlyList<FacturaResumenApi>>> FacturasAsync(CancellationToken ct = default) =>
        GetAsync<IReadOnlyList<FacturaResumenApi>>("api/facturas", ct);

    public Task<RespuestaApi<FacturaDetalleApi>> FacturaAsync(string numero, CancellationToken ct = default) =>
        GetAsync<FacturaDetalleApi>($"api/facturas/{E(numero)}", ct);

    static string E(string valor) => Uri.EscapeDataString(valor);

    Task<RespuestaApi<T>> GetAsync<T>(string ruta, CancellationToken ct) =>
        EnviarAsync<T>(new HttpRequestMessage(HttpMethod.Get, ruta), ct);

    Task<RespuestaApi<T>> PostAsync<T>(string ruta, object? cuerpo, CancellationToken ct) =>
        EnviarAsync<T>(new HttpRequestMessage(HttpMethod.Post, ruta)
        {
            Content = cuerpo is null ? null : JsonContent.Create(cuerpo, cuerpo.GetType(), options: Json),
        }, ct);

    async Task<RespuestaApi<T>> EnviarAsync<T>(HttpRequestMessage peticion, CancellationToken ct)
    {
        try
        {
            using (peticion)
            using (var respuesta = await http.SendAsync(peticion, ct))
            {
                var codigo = (int)respuesta.StatusCode;
                if (!respuesta.IsSuccessStatusCode)
                    return RespuestaApi<T>.Falla(codigo, await MensajeAsync(respuesta, ct));

                return await respuesta.Content.ReadFromJsonAsync<T>(Json, ct) is { } valor
                    ? RespuestaApi<T>.Ok(valor, codigo)
                    : RespuestaApi<T>.Falla(codigo, "El API respondió sin datos");
            }
        }
        catch (HttpRequestException)
        {
            return RespuestaApi<T>.Falla(0, "No se pudo conectar con el API");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return RespuestaApi<T>.Falla(0, "El API tardó demasiado en responder");
        }
        catch (JsonException)
        {
            return RespuestaApi<T>.Falla(0, "La respuesta del API no se pudo leer");
        }
    }

    static async Task<string> MensajeAsync(HttpResponseMessage respuesta, CancellationToken ct)
    {
        var generico = $"El API respondió con el error {(int)respuesta.StatusCode}";
        try
        {
            return (await respuesta.Content.ReadFromJsonAsync<ErrorApi>(Json, ct))?.Error ?? generico;
        }
        catch (JsonException)
        {
            return generico;
        }
    }
}
