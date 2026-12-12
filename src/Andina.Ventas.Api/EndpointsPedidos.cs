using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas del frente pedidos (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsPedidos
{
    record LineaEntrada(string? Producto, decimal? Cantidad, decimal? Precio, decimal? Descuento);

    record PedidoEntrada(string? Cliente, string? Sucursal, DateOnly? FechaEntrega, List<LineaEntrada?>? Lineas)
    {
        public PedidoSolicitado ADominio() => new(Cliente, FechaEntrega,
            [.. (Lineas ?? []).Select(l => new LineaSolicitada(l?.Producto ?? "", l?.Cantidad, l?.Precio, l?.Descuento))],
            Sucursal);
    }

    record PedidoCreadoDto(string Numero, string Estado, decimal Subtotal, decimal Iva, decimal Total, string[] Avisos)
    {
        public static PedidoCreadoDto De(Pedido p) =>
            new(p.Numero, p.Estado.ToString(), p.Subtotal, p.Iva, p.Total, []);
    }

    record LineaCalculadaDto(string Producto, string Descripcion, decimal Cantidad, decimal Precio, decimal Importe);

    record CalculoDto(IEnumerable<LineaCalculadaDto> Lineas, decimal Subtotal, decimal Iva, decimal Total)
    {
        public static CalculoDto De(Pedido p) => new(
            p.Lineas.Select(l => new LineaCalculadaDto(l.Producto, l.Descripcion, Cantidad(l.Cantidad),
                Dinero.Redondear(l.Precio), l.Importe)),
            p.Subtotal, p.Iva, p.Total);
    }

    record PedidoResumenDto(string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado, decimal Total)
    {
        public static PedidoResumenDto De(Pedido p) =>
            new(p.Numero, p.Cliente, p.NombreCliente, p.Fecha, p.Estado.ToString(), Dinero.Redondear(p.Total));
    }

    record LineaDetalleDto(string Producto, string Descripcion, decimal Cantidad, decimal PrecioSinIva, decimal TotalLinea);

    record PedidoDetalleDto(string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado, decimal Total,
        IEnumerable<LineaDetalleDto> Lineas, decimal Subtotal, decimal Iva, int Version)
    {
        public static PedidoDetalleDto De(Pedido p) => new(
            p.Numero, p.Cliente, p.NombreCliente, p.Fecha, p.Estado.ToString(), Dinero.Redondear(p.Total),
            p.Lineas.OrderBy(l => l.Orden).Select(l => new LineaDetalleDto(l.Producto, l.Descripcion, Cantidad(l.Cantidad),
                p.PrecioSinIva(l), Dinero.Redondear(l.Importe))),
            Dinero.Redondear(p.Subtotal), Dinero.Redondear(p.Iva), p.Version);
    }

    // La base devuelve 3.0000: en JSON la cantidad sale sin los ceros sobrantes.
    static decimal Cantidad(decimal valor) => valor / 1.0000000000000000000000000000m;

    public static void MapearPedidos(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/pedidos");

        // CA-01
        api.MapPost("", async (PedidoEntrada entrada, ServicioPedidos servicio, CancellationToken ct) =>
        {
            var resultado = await servicio.CrearAsync(entrada.ADominio(), ct);
            return resultado.Exito
                ? Results.Created($"/api/pedidos/{Uri.EscapeDataString(resultado.Valor.Numero)}",
                    PedidoCreadoDto.De(resultado.Valor))
                : ErroresHttp.Regla(resultado.Error);
        });

        // CA-33
        api.MapPost("/calcular", async (PedidoEntrada entrada, ServicioPedidos servicio, CancellationToken ct) =>
        {
            var resultado = await servicio.CalcularAsync(entrada.ADominio(), ct);
            return resultado.Exito ? Results.Ok(CalculoDto.De(resultado.Valor)) : ErroresHttp.Regla(resultado.Error);
        });

        // CA-34
        api.MapGet("", async (ServicioPedidos servicio, CancellationToken ct) =>
            Results.Ok((await servicio.ListarAsync(ct)).Select(PedidoResumenDto.De)));

        api.MapGet("/{numero}", async (string numero, ServicioPedidos servicio, CancellationToken ct) =>
            await servicio.BuscarAsync(numero, ct) is { } pedido
                ? Results.Ok(PedidoDetalleDto.De(pedido))
                : Results.NotFound(new { error = "El pedido no existe" }));
    }
}
