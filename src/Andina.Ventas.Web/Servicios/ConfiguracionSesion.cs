using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Endpoints;

namespace Andina.Ventas.Web.Servicios;

/// La sesión del front: una cookie que caduca sin actividad (specs/acceso.md).
public static class ConfiguracionSesion
{
    /// Marca los puntos que, sin ser una pantalla, cuentan como actividad del usuario.
    sealed class EsActividad;

    public static void AgregarSesion(this IServiceCollection servicios, IConfiguration configuracion, IWebHostEnvironment entorno)
    {
        var minutos = configuracion.GetValue("Sesion:MinutosSinActividad", 10);
        servicios.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(opciones =>
        {
            opciones.Cookie.Name = "Andina.Sesion";
            // CA-26: fuera de Development es Secure aunque la petición llegue por http desde un proxy.
            opciones.Cookie.HttpOnly = true;
            opciones.Cookie.SameSite = SameSiteMode.Lax;
            opciones.Cookie.SecurePolicy = entorno.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            opciones.LoginPath = "/entrar";
            opciones.ReturnUrlParameter = "volver";
            // CA-16: cada pantalla reinicia la cuenta; los archivos estáticos no.
            opciones.ExpireTimeSpan = TimeSpan.FromMinutes(minutos);
            opciones.SlidingExpiration = true;
            opciones.Events.OnCheckSlidingExpiration = contexto =>
            {
                var destino = contexto.HttpContext.GetEndpoint()?.Metadata;
                contexto.ShouldRenew = destino?.GetMetadata<ComponentTypeMetadata>() is not null
                    || destino?.GetMetadata<EsActividad>() is not null;
                return Task.CompletedTask;
            };
        });
        servicios.AddAuthorization();
        servicios.AddCascadingAuthenticationState();
    }

    public static void MapearSesion(this IEndpointRouteBuilder rutas)
    {
        // CA-15
        rutas.MapPost("/salir", async (HttpContext contexto, IAntiforgery antifalsificacion) =>
        {
            // Con la sesión ya caducada no hay nada que cerrar, y su token ya no vale.
            if (contexto.User.Identity?.IsAuthenticated == true)
            {
                if (!await antifalsificacion.IsRequestValidAsync(contexto)) return Results.BadRequest();
                await contexto.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
            return Results.LocalRedirect("/entrar");
        });

        // CA-16: lo llama wwwroot/sesion.js mientras se usa una pantalla ya abierta.
        rutas.MapGet("/sesion/actividad", () => Results.NoContent())
            .RequireAuthorization()
            .WithMetadata(new EsActividad());
    }
}
