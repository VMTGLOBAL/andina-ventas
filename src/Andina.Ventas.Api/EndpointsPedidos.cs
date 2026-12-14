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

    public static void MapearPedidos(this IEndpointRouteBuilder app)
    {
        // CA-01
        app.MapPost("/api/pedidos", async (SolicitudPedido solicitud, ServicioPedidos pedidos, CancellationToken ct) =>
            (await pedidos.CrearAsync(solicitud, ct)).AHttp(p =>
                Results.Created($"/api/pedidos/{Uri.EscapeDataString(p.Numero)}", PedidoCreadoDto.De(p))));
    }
}
