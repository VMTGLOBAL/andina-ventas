namespace Andina.Ventas.Web.Servicios;

/// Única puerta del front al API (docs/contrato-api.md).
public interface IApiVentas
{
    /// Valida usuario y clave; el API no guarda sesión.
    Task<RespuestaApi<SesionUsuario>> EntrarAsync(string usuario, string clave, CancellationToken ct = default);

    Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default);

    /// Lista: "minorista" o "mayorista". Nulo si el API responde 404.
    Task<Precio?> PrecioAsync(string producto, string lista, CancellationToken ct = default);

    /// Del más nuevo al más viejo.
    Task<IReadOnlyList<PedidoResumen>> PedidosAsync(CancellationToken ct = default);

    /// De la más nueva a la más vieja.
    Task<IReadOnlyList<FacturaResumen>> FacturasAsync(CancellationToken ct = default);

    /// Nulo si no existe.
    Task<PedidoDetalle?> PedidoAsync(string numero, CancellationToken ct = default);

    /// Nulo si no existe.
    Task<FacturaDetalle?> FacturaAsync(string numero, CancellationToken ct = default);

    /// Precios y totales sin guardar.
    Task<RespuestaApi<CalculoPedido>> CalcularPedidoAsync(PeticionPedido peticion, CancellationToken ct = default);

    Task<RespuestaApi<PedidoCreado>> CrearPedidoAsync(PeticionPedido peticion, CancellationToken ct = default);
    Task<RespuestaApi<FacturaCreada>> FacturarAsync(string numeroPedido, CancellationToken ct = default);
    Task<RespuestaApi<EntregaCreada>> EntregarAsync(string numeroPedido, CancellationToken ct = default);
}
