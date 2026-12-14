namespace Andina.Ventas.Web.Servicios;

// Las formas de docs/contrato-api.md. «Descuento» y «TarifaIva» son fracciones: 0.05 es 5 %.

public sealed record SesionApi(
    string Usuario, string Nombre, string Rol, IReadOnlyList<string> Menu, IReadOnlyList<string> Acciones);

public sealed record ClienteApi(string Codigo, string Nombre, string Lista, decimal Descuento, bool Exento, bool Bloqueado);

public sealed record ProductoApi(string Codigo, string Descripcion, decimal TarifaIva);

public sealed record PrecioApi(decimal SinIva, decimal Iva, decimal Final);

/// «Precio» y «Descuento» son opcionales: sin ellos, los de la lista del cliente.
public sealed record NuevaLineaApi(string Producto, decimal Cantidad, decimal? Precio = null, decimal? Descuento = null);

public sealed record NuevoPedidoApi(
    string Cliente, IReadOnlyList<NuevaLineaApi> Lineas, string? Sucursal = null, DateOnly? FechaEntrega = null);

/// La misma forma en calcular y en el detalle del pedido y de la factura.
public sealed record LineaApi(
    string Producto, string Descripcion, string Unidad, decimal Cantidad, decimal Precio, decimal Descuento, decimal Importe);

public sealed record CalculoApi(IReadOnlyList<LineaApi> Lineas, decimal Subtotal, decimal Iva, decimal Total);

public sealed record PedidoCreadoApi(
    string Numero, string Estado, decimal Subtotal, decimal Iva, decimal Total, IReadOnlyList<string> Avisos);

public sealed record PedidoResumenApi(
    string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado, decimal Total);

public sealed record PedidoDetalleApi(
    string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado, decimal Total,
    IReadOnlyList<LineaApi> Lineas, decimal Subtotal, decimal Iva, bool IvaIncluido, decimal SumaLineas, int Version,
    DateOnly? FechaEntrega = null);

public sealed record EntregaApi(string Numero, string Pedido, string EstadoPedido);

public sealed record FacturaCreadaApi(
    string Numero, string Pedido, decimal Subtotal, decimal Iva, decimal Total, string EstadoPedido);

public sealed record FacturaResumenApi(string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total);

public sealed record FacturaDetalleApi(
    string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total,
    decimal Subtotal, decimal Iva, bool IvaIncluido, decimal SumaLineas, string EstadoPedido, IReadOnlyList<LineaApi> Lineas);
