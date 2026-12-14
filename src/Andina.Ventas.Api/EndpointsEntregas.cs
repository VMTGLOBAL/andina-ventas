using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas del frente entregas (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsEntregas
{
    record EntregaCreadaDto(string Numero, string Pedido, string EstadoPedido);

    public static void MapearEntregas(this IEndpointRouteBuilder app)
    {
        // CA-01
        app.MapPost("/api/pedidos/{numero}/entrega", async (string numero, ServicioEntregas entregas,
            CancellationToken ct) =>
            (await entregas.EntregarAsync(numero, ct)).AHttp(e => Results.Json(
                new EntregaCreadaDto(e.Numero, e.Pedido, nameof(EstadoPedido.Entregado)),
                statusCode: StatusCodes.Status201Created)));
    }
}
