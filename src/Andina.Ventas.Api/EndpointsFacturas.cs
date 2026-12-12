using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas del frente facturas (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsFacturas
{
    record FacturaCreadaDto(string Numero, string Pedido, decimal Subtotal, decimal Iva, decimal Total, string EstadoPedido)
    {
        public static FacturaCreadaDto De(Factura f) =>
            new(f.Numero, f.Pedido, f.Subtotal, f.Iva, f.Total, nameof(Dominio.EstadoPedido.Facturado));
    }

    record FacturaResumenDto(string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total)
    {
        public static FacturaResumenDto De(Factura f) =>
            new(f.Numero, f.Pedido, f.NombreCliente, f.Fecha, Dinero.Redondear(f.Total));
    }

    // Los campos de la línea de un pedido, más precio y descuento (CA-09).
    record LineaFacturaDto(string Producto, string Descripcion, decimal Cantidad, decimal Precio, decimal PrecioSinIva,
        decimal Descuento, decimal TotalLinea);

    record FacturaDetalleDto(string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total,
        decimal Subtotal, decimal Iva, string EstadoPedido, IEnumerable<LineaFacturaDto> Lineas)
    {
        public static FacturaDetalleDto De(DetalleFactura d)
        {
            var f = d.Factura;
            return new(f.Numero, f.Pedido, f.NombreCliente, f.Fecha, Dinero.Redondear(f.Total),
                Dinero.Redondear(f.Subtotal), Dinero.Redondear(f.Iva), d.EstadoPedido.ToString(),
                f.Lineas.OrderBy(l => l.Orden).Select(l => new LineaFacturaDto(l.Producto, l.Descripcion,
                    EndpointsPedidos.Cantidad(l.Cantidad), Dinero.Redondear(l.Precio), f.PrecioSinIva(l),
                    EndpointsPedidos.Cantidad(l.Descuento), Dinero.Redondear(l.Importe))));
        }
    }

    public static void MapearFacturas(this IEndpointRouteBuilder app)
    {
        // CA-01
        app.MapPost("/api/pedidos/{numero}/factura", async (string numero, ServicioFacturas servicio, CancellationToken ct) =>
            await servicio.FacturarAsync(numero, ct) switch
            {
                null => ErroresHttp.NoExiste("El pedido no existe"), // CA-08
                { Exito: false } rechazo => ErroresHttp.Conflicto(rechazo.Error), // CA-07
                var factura => Results.Created($"/api/facturas/{Uri.EscapeDataString(factura.Valor.Numero)}",
                    FacturaCreadaDto.De(factura.Valor)),
            });

        var api = app.MapGroup("/api/facturas");

        // CA-10
        api.MapGet("", async (ServicioFacturas servicio, CancellationToken ct) =>
            Results.Ok((await servicio.ListarAsync(ct)).Select(FacturaResumenDto.De)));

        // CA-11
        api.MapGet("/{numero}", async (string numero, ServicioFacturas servicio, CancellationToken ct) =>
            await servicio.BuscarAsync(numero, ct) is { } detalle
                ? Results.Ok(FacturaDetalleDto.De(detalle))
                : ErroresHttp.NoExiste("La factura no existe"));
    }
}
