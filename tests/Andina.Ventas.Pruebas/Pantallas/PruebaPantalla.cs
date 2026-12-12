using Andina.Ventas.Web.Servicios;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

/// Base de las pruebas de pantallas: API doblada, reloj fijo y circuito interactivo.
public abstract class PruebaPantalla : BunitContext
{
    protected static readonly DateOnly Hoy = new(2026, 12, 12);

    protected ApiVentasDoble Api { get; } = new();

    protected PruebaPantalla()
    {
        Services.AddSingleton<IApiVentas>(Api);
        Services.AddSingleton<TimeProvider>(new RelojFijo());
        Interactivo(true);
    }

    protected void Interactivo(bool si) =>
        Renderer.SetRendererInfo(new RendererInfo(si ? "Server" : "Static", isInteractive: si));

    protected static string P(string id) => $"[data-prueba='{id}']";

    sealed class RelojFijo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(Hoy, new TimeOnly(15, 0), TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
