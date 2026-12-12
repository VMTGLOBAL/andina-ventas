using Andina.Ventas.Web.Servicios;

namespace Andina.Ventas.Pruebas.Pantallas;

/// Doble de IApiVentas: responde con lo que se le carga y anota cada llamada.
public sealed class ApiVentasDoble : IApiVentas
{
    public List<Cliente> Clientes { get; } = [];
    public List<Producto> Productos { get; } = [];
    public Dictionary<(string Producto, string Lista), Precio> Precios { get; } = [];
    public List<PedidoResumen> Pedidos { get; } = [];
    public List<FacturaResumen> Facturas { get; } = [];

    public List<string> Llamadas { get; } = [];

    public Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default) =>
        Responder<IReadOnlyList<Cliente>>("clientes", [.. Clientes]);

    public Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default) =>
        Responder<IReadOnlyList<Producto>>("productos", [.. Productos]);

    public Task<Precio?> PrecioAsync(string producto, string lista, CancellationToken ct = default) =>
        Responder($"precios {producto} {lista}", Precios.GetValueOrDefault((producto, lista)));

    public Task<IReadOnlyList<PedidoResumen>> PedidosAsync(CancellationToken ct = default) =>
        Responder<IReadOnlyList<PedidoResumen>>("pedidos", [.. Pedidos]);

    public Task<IReadOnlyList<FacturaResumen>> FacturasAsync(CancellationToken ct = default) =>
        Responder<IReadOnlyList<FacturaResumen>>("facturas", [.. Facturas]);

    Task<T> Responder<T>(string llamada, T respuesta)
    {
        Llamadas.Add(llamada);
        return Task.FromResult(respuesta);
    }
}
