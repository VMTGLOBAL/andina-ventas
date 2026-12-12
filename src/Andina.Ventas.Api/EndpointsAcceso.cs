using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Ruta del frente acceso (docs/contrato-api.md). Solo traduce HTTP ↔ Dominio.
public static class EndpointsAcceso
{
    record SesionEntrada(string? Usuario, string? Clave);

    public static void MapearAcceso(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/sesion", async (SesionEntrada entrada, ServicioAcceso servicio, CancellationToken ct) =>
        {
            if (entrada.Usuario is null || entrada.Clave is null)
                return Results.BadRequest(new { error = "Falta el usuario o la clave" });

            var resultado = await servicio.EntrarAsync(entrada.Usuario, entrada.Clave, ct);
            return resultado.Exito
                ? Results.Ok(resultado.Valor)
                : Results.Json(new { error = resultado.Error }, statusCode: StatusCodes.Status401Unauthorized);
        });
}
