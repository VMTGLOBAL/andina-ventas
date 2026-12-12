namespace Andina.Ventas.Dominio;

public enum EstadoPedido
{
    Pendiente,
    Entregado,
    Facturado,
}

/// Lo que se pide en una línea; sin Precio o Descuento se usan el de la lista y el del cliente.
public sealed record LineaPorArmar(Producto Producto, decimal Cantidad, decimal? Precio = null, decimal? Descuento = null);

/// Precio va en los términos de la lista del cliente; Importe es el total de la línea.
/// TarifaIva es la que se aplicó: 0 en los productos de tarifa 0 y en las sucursales exentas.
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
    public int Id { get; set; }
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

    /// Entrega el pedido completo; la entrega sale todavía sin número.
    public Resultado<Entrega> Entregar(DateOnly fecha)
    {
        // CA-04 de entregas
        if (Estado != EstadoPedido.Pendiente) return Resultado<Entrega>.Falla("El pedido ya está entregado");

        Estado = EstadoPedido.Entregado;
        Version++;
        // CA-01 y CA-03 de entregas: todas las líneas y los montos del pedido.
        return Resultado<Entrega>.Ok(new Entrega
        {
            PedidoId = Id,
            Pedido = Numero,
            Fecha = fecha,
            Subtotal = Subtotal,
            Iva = Iva,
            Total = Total,
            Lineas =
            [
                .. Lineas.OrderBy(l => l.Orden).Select(l => new LineaEntrega
                {
                    Orden = l.Orden,
                    Producto = l.Producto,
                    Descripcion = l.Descripcion,
                    Cantidad = l.Cantidad,
                    Precio = l.Precio,
                    Descuento = l.Descuento,
                    Importe = l.Importe,
                }),
            ],
        });
    }

    // CA-34: el precio de la línea sin el IVA que pueda llevar dentro.
    public decimal PrecioSinIva(LineaPedido linea) =>
        CalculadoraIva.PrecioSinIva(linea.Precio, linea.TarifaIva, PreciosConIva);

    /// Factura el pedido ya entregado; la factura sale todavía sin número.
    public Resultado<Factura> Facturar(DateOnly fecha)
    {
        // CA-07 de facturas
        if (Estado == EstadoPedido.Facturado) return Resultado<Factura>.Falla("El pedido ya está facturado");
        if (Estado != EstadoPedido.Entregado) return Resultado<Factura>.Falla("El pedido no tiene entrega");

        Estado = EstadoPedido.Facturado;
        Version++;
        // CA-05 y CA-09 de facturas: montos y líneas del pedido.
        return Resultado<Factura>.Ok(new Factura
        {
            PedidoId = Id,
            Pedido = Numero,
            Cliente = Cliente,
            NombreCliente = NombreCliente,
            Fecha = fecha,
            PreciosConIva = PreciosConIva,
            Subtotal = Subtotal,
            Iva = Iva,
            Total = Total,
            Lineas =
            [
                .. Lineas.OrderBy(l => l.Orden).Select(l => new LineaFactura
                {
                    Orden = l.Orden,
                    Producto = l.Producto,
                    Descripcion = l.Descripcion,
                    Cantidad = l.Cantidad,
                    Precio = l.Precio,
                    Descuento = l.Descuento,
                    TarifaIva = l.TarifaIva,
                    Importe = l.Importe,
                }),
            ],
        });
    }

    /// Arma un pedido Pendiente, todavía sin número.
    public static Resultado<Pedido> Crear(Cliente? cliente, string? sucursal, DateOnly? fecha, DateOnly? fechaEntrega,
        IReadOnlyList<LineaPorArmar> lineas)
    {
        static Resultado<Pedido> Falla(string error) => Resultado<Pedido>.Falla(error);

        // CA-13
        if (cliente is null) return Falla("Falta el cliente");
        if (cliente.ParaDocumento() is { Exito: false } rechazo) return Falla(rechazo.Error);
        if (string.IsNullOrWhiteSpace(sucursal)) return Falla("Falta la sucursal");
        // CA-16 y CA-25: la sucursal tiene que ser del cliente; su grupo de impuesto es el del pedido.
        if (cliente.Sucursales?.FirstOrDefault(s => s.Codigo == sucursal) is not { } elegida)
            return Falla("La sucursal no existe");
        if (fecha is not { } dia) return Falla("Falta la fecha");
        // CA-14
        if (lineas.Count == 0) return Falla("El pedido no tiene líneas");

        var detalle = new List<LineaPedido>(lineas.Count);
        var calculo = new List<LineaCalculo>(lineas.Count);
        foreach (var pedida in lineas)
        {
            // CA-15: la cantidad 0 se admite, como en el legado.
            if (pedida.Cantidad < 0) return Falla("La cantidad no puede ser negativa");
            if (pedida.Descuento is < 0 or > 1) return Falla("El descuento debe estar entre 0 y 100 %");

            // CA-25: lo que indique el vendedor; si no, CA-04 y CA-05 (lista) y CA-08 (descuento del cliente).
            var producto = pedida.Producto;
            var precio = pedida.Precio is { } indicado ? Dinero.Redondear(indicado) : cliente.Lista.Precio(producto);
            if (precio is not { } unitario) return Falla($"El producto {producto.Codigo} no tiene precio");

            var tarifa = elegida.Exenta ? 0m : producto.TarifaIva;
            var linea = new LineaCalculo(pedida.Cantidad, unitario, tarifa, pedida.Descuento ?? cliente.Descuento);
            calculo.Add(linea);
            detalle.Add(new LineaPedido
            {
                Orden = detalle.Count + 1,
                Producto = producto.Codigo,
                Descripcion = producto.Descripcion,
                Cantidad = linea.Cantidad,
                Precio = linea.Precio,
                Descuento = linea.Descuento,
                TarifaIva = linea.TarifaIva,
                Importe = CalculadoraIva.TotalLinea(linea),
            });
        }

        var totales = CalculadoraIva.Calcular(cliente with { Exento = elegida.Exenta }, calculo);
        // S15: mismo texto que el legado.
        if (totales.Total < 0) return Falla("Invoice total amount cannot be less than zero.");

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
