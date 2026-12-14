using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas del frente facturas (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsFacturas
{
    record FacturaCreadaDto(string Numero, string Pedido, decimal Subtotal, decimal Iva, decimal Total,
        string EstadoPedido)
    {
        public static FacturaCreadaDto De(Factura f) =>
            new(f.Numero, f.Pedido, f.Subtotal, f.Iva, f.Total, nameof(Dominio.EstadoPedido.Facturado));
    }

    record FacturaEnListaDto(string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total)
    {
        public static FacturaEnListaDto De(Factura f) => new(f.Numero, f.Pedido, f.NombreCliente, f.Fecha, f.Total);
    }

    record FacturaDto(string Numero, string Pedido, string NombreCliente, DateOnly Fecha, decimal Total,
        decimal Subtotal, decimal Iva, bool IvaIncluido, decimal SumaLineas, string EstadoPedido,
        IEnumerable<LineaDto> Lineas)
    {
        public static FacturaDto De(FacturaDetalle d)
        {
            var f = d.Factura;
            return new(f.Numero, f.Pedido, f.NombreCliente, f.Fecha, f.Total, f.Subtotal, f.Iva, f.IvaIncluido,
                f.SumaLineas, d.EstadoPedido.ToString(), f.Lineas.Select(LineaDto.De));
        }
    }

    public static void MapearFacturas(this IEndpointRouteBuilder app)
    {
        // CA-01
        app.MapPost("/api/pedidos/{numero}/factura", async (string numero, ServicioFacturas facturas,
            CancellationToken ct) =>
            (await facturas.FacturarAsync(numero, ct)).AHttp(f =>
                Results.Created($"/api/facturas/{Uri.EscapeDataString(f.Numero)}", FacturaCreadaDto.De(f))));

        // CA-10
        app.MapGet("/api/facturas", async (ServicioFacturas facturas, CancellationToken ct) =>
            Results.Ok((await facturas.ListarAsync(ct)).Select(FacturaEnListaDto.De)));

        // CA-11
        app.MapGet("/api/facturas/{numero}", async (string numero, ServicioFacturas facturas, CancellationToken ct) =>
            (await facturas.BuscarAsync(numero, ct)).AHttp(d => Results.Ok(FacturaDto.De(d))));
    }
}
