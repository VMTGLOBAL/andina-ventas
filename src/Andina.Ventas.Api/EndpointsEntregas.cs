using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas del frente entregas (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsEntregas
{
    record EntregaDto(string Numero, string Pedido, string EstadoPedido);

    public static void MapearEntregas(this IEndpointRouteBuilder app) =>
        // CA-01
        app.MapPost("/api/pedidos/{numero}/entrega", async (string numero, ServicioEntregas servicio, CancellationToken ct) =>
            await servicio.EntregarAsync(numero, ct) switch
            {
                null => ErroresHttp.NoExiste("El pedido no existe"), // CA-05
                { Exito: false } rechazo => ErroresHttp.Conflicto(rechazo.Error), // CA-04
                var entrega => Results.Json(
                    new EntregaDto(entrega.Valor.Numero, entrega.Valor.Pedido, nameof(EstadoPedido.Entregado)),
                    statusCode: StatusCodes.Status201Created),
            });
}
