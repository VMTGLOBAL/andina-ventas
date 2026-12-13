namespace Andina.Ventas.Web.Servicios;

/// Formas de las respuestas de docs/contrato-api.md.
public sealed record Cliente(string Codigo, string Nombre, string Lista, decimal Descuento, bool Exento, bool Bloqueado);

/// TarifaIva es una fracción: 0.15 o 0.
public sealed record Producto(string Codigo, string Descripcion, decimal TarifaIva);

public sealed record Precio(decimal SinIva, decimal Iva, decimal Final);

public sealed record PedidoResumen(string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado, decimal Total);

public sealed record FacturaResumen(string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total);

public sealed record LineaDocumento(string Producto, string Descripcion, decimal Cantidad, decimal PrecioSinIva, decimal TotalLinea);

public sealed record PedidoDetalle(string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado,
    decimal Total, IReadOnlyList<LineaDocumento> Lineas, decimal Subtotal, decimal Iva);

public sealed record FacturaDetalle(string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total,
    decimal Subtotal, decimal Iva, string EstadoPedido, IReadOnlyList<LineaDocumento> Lineas);

/// Cuerpo de POST /api/pedidos y de POST /api/pedidos/calcular.
public sealed record PeticionPedido(string Cliente, IReadOnlyList<LineaPedida> Lineas);

public sealed record LineaPedida(string Producto, decimal Cantidad);

public sealed record LineaCalculada(string Producto, string Descripcion, decimal Cantidad, decimal Precio, decimal Importe);

public sealed record CalculoPedido(IReadOnlyList<LineaCalculada> Lineas, decimal Subtotal, decimal Iva, decimal Total);

public sealed record PedidoCreado(string Numero, string Estado, decimal Subtotal, decimal Iva, decimal Total);

public sealed record FacturaCreada(string Numero, string Pedido, decimal Subtotal, decimal Iva, decimal Total, string EstadoPedido);

public sealed record EntregaCreada(string Numero, string Pedido, string EstadoPedido);

/// Resultado de una operación del API: el valor, o el mensaje de error. Conflicto es un 409.
public sealed record RespuestaApi<T>(T? Valor, string? Error, bool Conflicto = false) where T : class;

/// Respuesta de POST /api/sesion: quién entró, qué opciones ve y qué botones usa.
public sealed record SesionUsuario(string Usuario, string Nombre, string Rol, IReadOnlyList<string> Menu, IReadOnlyList<string> Acciones);
