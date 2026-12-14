using Andina.Ventas.Web.Servicios;

namespace Andina.Ventas.Pruebas.Pantallas;

/// Doble de IApiVentas: cada prueba llena los datos que necesita y revisa las llamadas anotadas.
public sealed class ApiVentasDoble : IApiVentas
{
    public List<string> Llamadas { get; } = [];
    public int Veces(string llamada) => Llamadas.Count(l => l == llamada);

    public List<ClienteApi> Clientes { get; } = [];
    public List<ProductoApi> Productos { get; } = [];
    public Dictionary<(string Producto, string Lista), PrecioApi> Precios { get; } = [];
    public List<PedidoResumenApi> Pedidos { get; } = [];
    public List<PedidoDetalleApi> DetallesPedido { get; } = [];
    public List<FacturaResumenApi> Facturas { get; } = [];
    public List<FacturaDetalleApi> DetallesFactura { get; } = [];

    public RespuestaApi<SesionApi>? Sesion { get; set; }
    public RespuestaApi<PedidoCreadoApi>? PedidoCreado { get; set; }
    /// Lo que respondería POST /api/pedidos/calcular según lo que se le envía.
    public Func<NuevoPedidoApi, RespuestaApi<CalculoApi>>? Calculo { get; set; }
    public List<NuevoPedidoApi> Creados { get; } = [];
    public List<NuevoPedidoApi> Calculados { get; } = [];
    public RespuestaApi<EntregaApi>? Entrega { get; set; }
    public RespuestaApi<FacturaCreadaApi>? FacturaCreada { get; set; }

    /// Si tiene texto, las consultas fallan con ese mensaje.
    public string? Caido { get; set; }

    Task<RespuestaApi<T>> Consulta<T>(string llamada, T? valor)
    {
        Llamadas.Add(llamada);
        if (Caido is not null) return Task.FromResult(RespuestaApi<T>.Falla(0, Caido));
        return Task.FromResult(valor is null ? RespuestaApi<T>.Falla(404, "No existe") : RespuestaApi<T>.Ok(valor));
    }

    Task<RespuestaApi<T>> Accion<T>(string llamada, RespuestaApi<T>? respuesta)
    {
        Llamadas.Add(llamada);
        return Task.FromResult(respuesta ?? throw new InvalidOperationException($"La prueba no preparó la respuesta de {llamada}"));
    }

    public Task<RespuestaApi<SesionApi>> IniciarSesionAsync(string usuario, string clave, CancellationToken ct = default) =>
        Accion("POST /api/sesion", Sesion);

    public Task<RespuestaApi<IReadOnlyList<ClienteApi>>> ClientesAsync(CancellationToken ct = default) =>
        Consulta<IReadOnlyList<ClienteApi>>("GET /api/clientes", Clientes);

    public Task<RespuestaApi<ClienteApi>> ClienteAsync(string codigo, CancellationToken ct = default) =>
        Consulta($"GET /api/clientes/{codigo}", Clientes.FirstOrDefault(c => c.Codigo == codigo));

    public Task<RespuestaApi<IReadOnlyList<ProductoApi>>> ProductosAsync(CancellationToken ct = default) =>
        Consulta<IReadOnlyList<ProductoApi>>("GET /api/productos", Productos);

    public Task<RespuestaApi<ProductoApi>> ProductoAsync(string codigo, CancellationToken ct = default) =>
        Consulta($"GET /api/productos/{codigo}", Productos.FirstOrDefault(p => p.Codigo == codigo));

    public Task<RespuestaApi<PrecioApi>> PrecioAsync(string producto, string lista, CancellationToken ct = default) =>
        Consulta($"GET /api/precios?producto={producto}&lista={lista}", Precios.GetValueOrDefault((producto, lista)));

    public Task<RespuestaApi<IReadOnlyList<PedidoResumenApi>>> PedidosAsync(CancellationToken ct = default) =>
        Consulta<IReadOnlyList<PedidoResumenApi>>("GET /api/pedidos", Pedidos);

    public Task<RespuestaApi<PedidoDetalleApi>> PedidoAsync(string numero, CancellationToken ct = default) =>
        Consulta($"GET /api/pedidos/{numero}", DetallesPedido.FirstOrDefault(p => p.Numero == numero));

    public Task<RespuestaApi<PedidoCreadoApi>> CrearPedidoAsync(NuevoPedidoApi pedido, CancellationToken ct = default)
    {
        Creados.Add(pedido);
        return Accion("POST /api/pedidos", PedidoCreado);
    }

    public Task<RespuestaApi<CalculoApi>> CalcularPedidoAsync(NuevoPedidoApi pedido, CancellationToken ct = default)
    {
        Calculados.Add(pedido);
        return Accion("POST /api/pedidos/calcular", Calculo?.Invoke(pedido));
    }

    public Task<RespuestaApi<EntregaApi>> EntregarAsync(string numero, CancellationToken ct = default) =>
        Accion($"POST /api/pedidos/{numero}/entrega", Entrega);

    public Task<RespuestaApi<FacturaCreadaApi>> FacturarAsync(string numero, CancellationToken ct = default) =>
        Accion($"POST /api/pedidos/{numero}/factura", FacturaCreada);

    public Task<RespuestaApi<IReadOnlyList<FacturaResumenApi>>> FacturasAsync(CancellationToken ct = default) =>
        Consulta<IReadOnlyList<FacturaResumenApi>>("GET /api/facturas", Facturas);

    public Task<RespuestaApi<FacturaDetalleApi>> FacturaAsync(string numero, CancellationToken ct = default) =>
        Consulta($"GET /api/facturas/{numero}", DetallesFactura.FirstOrDefault(f => f.Numero == numero));
}
