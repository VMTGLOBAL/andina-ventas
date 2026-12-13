namespace Andina.Ventas.Dominio;

/// Lo despachado de una línea del pedido. No lleva IVA por línea: el IVA es del documento.
public sealed class LineaEntrega
{
    public int Orden { get; init; }
    public string Producto { get; init; } = "";
    public string Descripcion { get; init; } = "";
    public decimal Cantidad { get; init; }
    public decimal Precio { get; init; }
    public decimal Descuento { get; init; }
    public decimal Importe { get; init; }
}

/// Nota de entrega de un pedido completo.
public sealed class Entrega
{
    public int Id { get; set; }
    public string Numero { get; set; } = "";
    public int PedidoId { get; init; }
    public string Pedido { get; init; } = "";
    public DateOnly Fecha { get; init; }
    public decimal Subtotal { get; init; }
    public decimal Iva { get; init; }
    public decimal Total { get; init; }
    public List<LineaEntrega> Lineas { get; init; } = [];
}
