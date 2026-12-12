namespace Andina.Ventas.Web.Servicios;

/// Formas de las respuestas de docs/contrato-api.md.
public sealed record Cliente(string Codigo, string Nombre, string Lista, decimal Descuento, bool Exento, bool Bloqueado);

/// TarifaIva es una fracción: 0.15 o 0.
public sealed record Producto(string Codigo, string Descripcion, decimal TarifaIva);

public sealed record Precio(decimal SinIva, decimal Iva, decimal Final);

public sealed record PedidoResumen(string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado, decimal Total);

public sealed record FacturaResumen(string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total);
