namespace Andina.Ventas.Dominio;

public enum EstadoPedido
{
    Pendiente,
    Entregado,
    Facturado,
}

/// Precio va en los términos de la lista del cliente; Importe es el total de la línea.
public sealed class LineaPedido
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

public sealed class Pedido
{
    public int Id { get; init; }
    public string Numero { get; set; } = "";
    public string Cliente { get; init; } = "";
    public string NombreCliente { get; init; } = "";
    public string Sucursal { get; init; } = "";
    public DateOnly Fecha { get; init; }
    public DateOnly FechaEntrega { get; init; }
    public bool PreciosConIva { get; init; }
    public EstadoPedido Estado { get; set; }
    public decimal Subtotal { get; init; }
    public decimal Iva { get; init; }
    public decimal Total { get; init; }
    public int Version { get; set; } = 1;
    public List<LineaPedido> Lineas { get; init; } = [];

    /// Arma un pedido Pendiente, todavía sin número.
    public static Resultado<Pedido> Crear(Cliente? cliente, string? sucursal, DateOnly? fecha, DateOnly? fechaEntrega,
        IReadOnlyList<(Producto Producto, decimal Cantidad)> lineas)
    {
        // CA-13
        if (cliente is null) return Resultado<Pedido>.Falla("Falta el cliente");
        if (cliente.ParaDocumento() is { Exito: false } rechazo) return Resultado<Pedido>.Falla(rechazo.Error);
        if (string.IsNullOrWhiteSpace(sucursal)) return Resultado<Pedido>.Falla("Falta la sucursal");
        if (fecha is not { } dia) return Resultado<Pedido>.Falla("Falta la fecha");

        var detalle = new List<LineaPedido>(lineas.Count);
        var calculo = new List<LineaCalculo>(lineas.Count);
        foreach (var (producto, cantidad) in lineas)
        {
            // CA-04 y CA-05: el precio es el de la lista del cliente.
            if (cliente.Lista.Precio(producto) is not { } precio)
                return Resultado<Pedido>.Falla($"El producto {producto.Codigo} no tiene precio");

            // CA-08: cada línea lleva el descuento del cliente.
            var linea = new LineaCalculo(cantidad, precio, producto.TarifaIva, cliente.Descuento);
            calculo.Add(linea);
            detalle.Add(new LineaPedido
            {
                Orden = detalle.Count + 1,
                Producto = producto.Codigo,
                Descripcion = producto.Descripcion,
                Cantidad = cantidad,
                Precio = precio,
                Descuento = cliente.Descuento,
                TarifaIva = producto.TarifaIva,
                Importe = CalculadoraIva.TotalLinea(linea),
            });
        }

        var totales = CalculadoraIva.Calcular(cliente, calculo);
        return Resultado<Pedido>.Ok(new Pedido
        {
            Cliente = cliente.Codigo,
            NombreCliente = cliente.Nombre,
            Sucursal = sucursal,
            Fecha = dia,
            FechaEntrega = fechaEntrega ?? dia,
            PreciosConIva = cliente.Lista.IncluyeIva,
            Subtotal = totales.Subtotal,
            Iva = totales.Iva,
            Total = totales.Total,
            Lineas = detalle,
        });
    }
}
