using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

namespace Andina.Ventas.Paridad;

/// Llama al sistema nuevo según docs/contrato-api.md.
public sealed class ApiNuevo(HttpClient http, Configuracion cfg)
{
    public async Task<string?> SaludAsync()
    {
        try
        {
            var r = await http.GetAsync("/api/salud");
            return r.IsSuccessStatusCode ? null : $"GET /api/salud respondió {(int)r.StatusCode}: {await r.Content.ReadAsStringAsync()}";
        }
        catch (HttpRequestException ex)
        {
            return $"El API no responde en {cfg.NuevoUrl} ({ex.Message}). Arráncalo con: dotnet run --project src/Andina.Ventas.Api";
        }
    }

    public async Task<Resultado> FacturarAsync(Escenario e)
    {
        var reloj = Stopwatch.StartNew();
        var pedido = await PostAsync("/api/pedidos", new
        {
            cliente = e.Cliente,
            lineas = e.Lineas.Select(l => new { producto = l.Producto, cantidad = l.Cantidad }),
        });
        if (!cfg.ComparaFactura)
        {
            reloj.Stop();
            return new Resultado(Num(pedido, "subtotal"), Num(pedido, "iva"), Num(pedido, "total"),
                null, null, reloj.ElapsedMilliseconds);
        }

        var numeroPedido = pedido.GetProperty("numero").GetString();
        var factura = await PostAsync($"/api/pedidos/{Uri.EscapeDataString(numeroPedido!)}/factura", new { });
        reloj.Stop();
        return new Resultado(Num(factura, "subtotal"), Num(factura, "iva"), Num(factura, "total"),
            factura.GetProperty("numero").GetString(), factura.GetProperty("estadoPedido").GetString(),
            reloj.ElapsedMilliseconds);
    }

    async Task<JsonElement> PostAsync(string ruta, object cuerpo)
    {
        var r = await http.PostAsJsonAsync(ruta, cuerpo);
        var texto = await r.Content.ReadAsStringAsync();
        if (!r.IsSuccessStatusCode)
            throw new InvalidOperationException($"POST {ruta} respondió {(int)r.StatusCode}: {texto}");
        return JsonDocument.Parse(texto).RootElement.Clone();
    }

    static decimal Num(JsonElement e, string campo) => Math.Round(e.GetProperty(campo).GetDecimal(), 2);
}
