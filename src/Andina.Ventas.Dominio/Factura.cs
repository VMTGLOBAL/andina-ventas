namespace Andina.Ventas.Dominio;

/// Copia de la línea del pedido: los precios no se vuelven a buscar al facturar.
public sealed class LineaFactura
{
    public int Orden { get; init; }
    public string Producto { get; init; } = "";
    public string Descripcion { get; init; } = "";
    public decimal Cantidad { get; init; }
    public decimal Precio { get; init; }
    public decimal Descuento { get; init; }
    public decimal TarifaIva { get; init; }
    public decimal Importe { get; init; }
}

/// Factura de un pedido completo.
public sealed class Factura
{
    public int Id { get; set; }
    public string Numero { get; set; } = "";
    public int PedidoId { get; init; }
    public string Pedido { get; init; } = "";
    public string Cliente { get; init; } = "";
    public string NombreCliente { get; init; } = "";
    public DateOnly Fecha { get; init; }
    public bool PreciosConIva { get; init; }
    public decimal Subtotal { get; init; }
    public decimal Iva { get; init; }
    public decimal Total { get; init; }
    public List<LineaFactura> Lineas { get; init; } = [];

    public decimal PrecioSinIva(LineaFactura linea) =>
        CalculadoraIva.PrecioSinIva(linea.Precio, linea.TarifaIva, PreciosConIva);
}
