using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas del frente acceso (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsAcceso
{
    record Credenciales(string? Usuario, string? Clave);

    public static void MapearAcceso(this IEndpointRouteBuilder app)
    {
        // CA-01
        app.MapPost("/api/sesion", async (Credenciales credenciales, ServicioAcceso acceso, CancellationToken ct) =>
            credenciales is { Usuario: { } usuario, Clave: { } clave }
                ? (await acceso.EntrarAsync(usuario, clave, ct)).AHttp(Results.Ok)
                : Errores.PeticionMala("Falta el usuario o la clave"));
    }
}
