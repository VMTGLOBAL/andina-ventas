using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas del frente pedidos (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsPedidos
{
    record LineaEntrada(string? Producto, decimal Cantidad);

    record PedidoEntrada(string? Cliente, DateOnly? FechaEntrega, List<LineaEntrada>? Lineas)
    {
        public PedidoSolicitado ADominio() => new(Cliente, FechaEntrega,
            [.. (Lineas ?? []).Select(l => new LineaSolicitada(l?.Producto ?? "", l?.Cantidad ?? 0))]);
    }

    record PedidoCreadoDto(string Numero, string Estado, decimal Subtotal, decimal Iva, decimal Total, string[] Avisos)
    {
        public static PedidoCreadoDto De(Pedido p) =>
            new(p.Numero, p.Estado.ToString(), p.Subtotal, p.Iva, p.Total, []);
    }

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
    }
}
