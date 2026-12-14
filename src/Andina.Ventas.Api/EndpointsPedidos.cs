using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas del frente pedidos (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsPedidos
{
    record PedidoCreadoDto(string Numero, string Estado, decimal Subtotal, decimal Iva, decimal Total, string[] Avisos)
    {
        // Los avisos (precio bajo costo) son del corte 2.
        public static PedidoCreadoDto De(Pedido p) => new(p.Numero, p.Estado.ToString(), p.Subtotal, p.Iva, p.Total, []);
    }

    record CalculoDto(IEnumerable<LineaDto> Lineas, decimal Subtotal, decimal Iva, decimal Total)
    {
        public static CalculoDto De(PedidoCalculado c) =>
            new(c.Lineas.Select(LineaDto.De), c.Totales.Subtotal, c.Totales.Iva, c.Totales.Total);
    }

    record PedidoEnListaDto(string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado,
        decimal Total)
    {
        public static PedidoEnListaDto De(Pedido p) =>
            new(p.Numero, p.Cliente, p.NombreCliente, p.Fecha, p.Estado.ToString(), p.Total);
    }

    record PedidoDto(string Numero, string Cliente, string NombreCliente, DateOnly Fecha, string Estado, decimal Total,
        IEnumerable<LineaDto> Lineas, decimal Subtotal, decimal Iva, bool IvaIncluido, decimal SumaLineas, int Version,
        DateOnly? FechaEntrega)
    {
        public static PedidoDto De(Pedido p) => new(p.Numero, p.Cliente, p.NombreCliente, p.Fecha, p.Estado.ToString(),
            p.Total, p.Lineas.Select(LineaDto.De), p.Subtotal, p.Iva, p.IvaIncluido, p.SumaLineas, p.Version,
            p.FechaEntrega);
    }

    public static void MapearPedidos(this IEndpointRouteBuilder app)
    {
        // CA-01
        app.MapPost("/api/pedidos", async (SolicitudPedido solicitud, ServicioPedidos pedidos, CancellationToken ct) =>
            (await pedidos.CrearAsync(solicitud, ct)).AHttp(p =>
                Results.Created($"/api/pedidos/{Uri.EscapeDataString(p.Numero)}", PedidoCreadoDto.De(p))));

        // CA-33
        app.MapPost("/api/pedidos/calcular", async (SolicitudPedido solicitud, ServicioPedidos pedidos,
            CancellationToken ct) =>
            (await pedidos.CalcularAsync(solicitud, ct)).AHttp(c => Results.Ok(CalculoDto.De(c))));

        // CA-34
        app.MapGet("/api/pedidos", async (ServicioPedidos pedidos, CancellationToken ct) =>
            Results.Ok((await pedidos.ListarAsync(ct)).Select(PedidoEnListaDto.De)));

        app.MapGet("/api/pedidos/{numero}", async (string numero, ServicioPedidos pedidos, CancellationToken ct) =>
            (await pedidos.BuscarAsync(numero, ct)).AHttp(p => Results.Ok(PedidoDto.De(p))));
    }
}
