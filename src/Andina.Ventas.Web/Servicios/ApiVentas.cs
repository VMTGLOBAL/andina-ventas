using System.Net;
using System.Net.Http.Json;

namespace Andina.Ventas.Web.Servicios;

public sealed class ApiVentas(HttpClient http) : IApiVentas
{
    public Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default) =>
        ListaAsync<Cliente>("api/clientes", ct);

    public Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default) =>
        ListaAsync<Producto>("api/productos", ct);

    public async Task<Precio?> PrecioAsync(string producto, string lista, CancellationToken ct = default)
    {
        using var respuesta = await http.GetAsync(
            $"api/precios?producto={Uri.EscapeDataString(producto)}&lista={Uri.EscapeDataString(lista)}", ct);
        if (respuesta.StatusCode == HttpStatusCode.NotFound) return null;
        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadFromJsonAsync<Precio>(ct);
    }

    public Task<IReadOnlyList<PedidoResumen>> PedidosAsync(CancellationToken ct = default) =>
        ListaAsync<PedidoResumen>("api/pedidos", ct);

    public Task<IReadOnlyList<FacturaResumen>> FacturasAsync(CancellationToken ct = default) =>
        ListaAsync<FacturaResumen>("api/facturas", ct);

    async Task<IReadOnlyList<T>> ListaAsync<T>(string ruta, CancellationToken ct) =>
        await http.GetFromJsonAsync<List<T>>(ruta, ct) ?? [];
}
