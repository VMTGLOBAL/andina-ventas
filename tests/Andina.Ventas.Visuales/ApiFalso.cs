using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Andina.Ventas.Visuales;

public enum ModoPedidos { ConDatos, Vacio, Error }

/// Responde lo mínimo del contrato que necesitan /entrar y /pedidos, siempre con los mismos datos.
public sealed class ApiFalso : IAsyncDisposable
{
    public const string ClaveCorrecta = "clave-correcta";

    readonly WebApplication _app;

    public ModoPedidos Modo { get; set; } = ModoPedidos.ConDatos;
    public string Url { get; private set; } = "";

    public ApiFalso()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _app = builder.Build();

        _app.MapPost("/api/sesion", (Credenciales c) => c.Clave == ClaveCorrecta
            ? Results.Json(new
            {
                usuario = "visual",
                nombre = "Usuario de prueba",
                rol = "Ventas (taller)",
                menu = new[] { "inicio", "clientes", "productos", "pedidos", "facturas" },
                acciones = new[] { "entregar", "facturar" },
            })
            : Results.Json(new { error = "Usuario o clave incorrectos" }, statusCode: 401));

        _app.MapGet("/api/pedidos", () => Modo switch
        {
            ModoPedidos.Vacio => Results.Json(Array.Empty<object>()),
            ModoPedidos.Error => Results.Json(new { error = "No se pudieron leer los pedidos" }, statusCode: 500),
            _ => Results.Json(new[]
            {
                Pedido("PED-00003", "Hotel Mirador del Pacífico", "2026-11-27", "Pendiente", 991.09m),
                Pedido("PED-00002", "Distribuidora Los Andes S.A.", "2026-11-12", "Entregado", 1684.80m),
                Pedido("PED-00001", "Ferretería El Tornillo Feliz Cía. Ltda.", "2026-11-09", "Facturado", 2507.87m),
            }),
        });
    }

    static object Pedido(string numero, string nombreCliente, string fecha, string estado, decimal total) =>
        new { numero, cliente = "1", nombreCliente, fecha, estado, total };

    public async Task IniciarAsync()
    {
        await _app.StartAsync();
        Url = _app.Urls.First();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    sealed record Credenciales(string? Usuario, string? Clave);
}
