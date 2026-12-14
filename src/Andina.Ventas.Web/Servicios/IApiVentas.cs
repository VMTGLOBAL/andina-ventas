namespace Andina.Ventas.Web.Servicios;

/// El único acceso del front al sistema: las rutas del corte 1 de docs/contrato-api.md.
public interface IApiVentas
{
    /// POST /api/sesion
    Task<RespuestaApi<SesionApi>> IniciarSesionAsync(string usuario, string clave, CancellationToken ct = default);

    /// GET /api/clientes
    Task<RespuestaApi<IReadOnlyList<ClienteApi>>> ClientesAsync(CancellationToken ct = default);

    /// GET /api/clientes/{codigo}
    Task<RespuestaApi<ClienteApi>> ClienteAsync(string codigo, CancellationToken ct = default);

    /// GET /api/productos
    Task<RespuestaApi<IReadOnlyList<ProductoApi>>> ProductosAsync(CancellationToken ct = default);

    /// GET /api/productos/{codigo}
    Task<RespuestaApi<ProductoApi>> ProductoAsync(string codigo, CancellationToken ct = default);

    /// GET /api/precios; «lista» es minorista o mayorista.
    Task<RespuestaApi<PrecioApi>> PrecioAsync(string producto, string lista, CancellationToken ct = default);

    /// GET /api/pedidos
    Task<RespuestaApi<IReadOnlyList<PedidoResumenApi>>> PedidosAsync(CancellationToken ct = default);

    /// GET /api/pedidos/{numero}
    Task<RespuestaApi<PedidoDetalleApi>> PedidoAsync(string numero, CancellationToken ct = default);

    /// POST /api/pedidos
    Task<RespuestaApi<PedidoCreadoApi>> CrearPedidoAsync(NuevoPedidoApi pedido, CancellationToken ct = default);

    /// POST /api/pedidos/calcular
    Task<RespuestaApi<CalculoApi>> CalcularPedidoAsync(NuevoPedidoApi pedido, CancellationToken ct = default);

    /// POST /api/pedidos/{numero}/entrega
    Task<RespuestaApi<EntregaApi>> EntregarAsync(string numero, CancellationToken ct = default);

    /// POST /api/pedidos/{numero}/factura
    Task<RespuestaApi<FacturaCreadaApi>> FacturarAsync(string numero, CancellationToken ct = default);

    /// GET /api/facturas
    Task<RespuestaApi<IReadOnlyList<FacturaResumenApi>>> FacturasAsync(CancellationToken ct = default);

    /// GET /api/facturas/{numero}
    Task<RespuestaApi<FacturaDetalleApi>> FacturaAsync(string numero, CancellationToken ct = default);
}
