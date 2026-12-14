namespace Andina.Ventas.Dominio;

public enum EstadoPedido
{
    Pendiente,
    Entregado,
    Facturado,
}

/// Línea guardada de un documento: precio e importe en los términos de su lista (regla de dinero 9).
public sealed record LineaDocumento(string Producto, string Descripcion, string Unidad, decimal Cantidad,
    decimal Precio, decimal Descuento, decimal TarifaIva, decimal Importe)
{
    public LineaCalculo Calculo => new(Cantidad, Precio, Descuento, TarifaIva);

    public static LineaDocumento De(Producto producto, decimal cantidad, decimal precio, decimal descuento)
    {
        var importe = new LineaCalculo(cantidad, precio, descuento, producto.TarifaIva).Importe; // CA-09
        return new(producto.Codigo, producto.Descripcion, producto.Unidad, cantidad, precio, descuento,
            producto.TarifaIva, importe);
    }
}

/// Un pedido del sistema nuevo. Guarda lo que valía al crearse: no depende de los maestros del legado.
public sealed class Pedido
{
    public required string Numero { get; init; }
    public required string Cliente { get; init; }
    public required string NombreCliente { get; init; }
    public required string Sucursal { get; init; }
    public required DateOnly Fecha { get; init; }
    public DateOnly? FechaEntrega { get; init; }
    public EstadoPedido Estado { get; set; }
    public required bool IvaIncluido { get; init; }
    public required bool Exento { get; init; }
    public required decimal SumaLineas { get; init; }
    public required decimal Subtotal { get; init; }
    public required decimal Iva { get; init; }
    public required decimal Total { get; init; }
    public int Version { get; set; }
    public required List<LineaDocumento> Lineas { get; init; }
}

/// Lo que pide el vendedor. Los campos pueden faltar en la petición.
public sealed record SolicitudPedido(string? Cliente, DateOnly? FechaEntrega, IReadOnlyList<LineaSolicitada>? Lineas);

public sealed record LineaSolicitada(string? Producto, decimal Cantidad);
