using Andina.Ventas.Web.Servicios;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

/// Base de las pruebas de pantalla: circuito interactivo, doble del API y fecha fija.
public abstract class ContextoPantalla : BunitContext
{
    protected static readonly DateOnly Hoy = new(2026, 12, 14);

    protected ApiVentasDoble Api { get; } = new();

    readonly BunitAuthorizationContext _autorizacion;

    protected ContextoPantalla()
    {
        Services.AddSingleton<IApiVentas>(Api);
        Services.AddSingleton<TimeProvider>(new RelojFijo(Hoy));
        _autorizacion = AddAuthorization();
        // Las pantallas piden sesión (specs/acceso.md): salvo que la prueba diga otra cosa, un rol que puede todo.
        Usuario(FrontEnMemoria.Vendedor);
        Circuito(interactivo: true);
    }

    protected void Usuario(SesionApi sesion)
    {
        _autorizacion.SetAuthorized(sesion.Usuario);
        _autorizacion.SetClaims(SesionFront.CrearPrincipal(sesion).Claims.ToArray());
    }

    protected void Circuito(bool interactivo) =>
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: interactivo));

    sealed class RelojFijo(DateOnly hoy) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(hoy.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
