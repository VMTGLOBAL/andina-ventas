using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Andina.Ventas.Paridad;

/// Hace en el front Blazor lo que haría un vendedor: crea el pedido y lo factura desde su detalle.
/// Usa solo los atributos data-prueba de specs/pantallas.md, así que el diseño puede cambiar sin romper la prueba.
public sealed class NuevoWeb(IPage pagina, Configuracion cfg)
{
    static readonly string[] Pantallas = ["", "clientes", "productos", "pedidos", "facturas"];

    string Fotos => Path.Combine(cfg.CarpetaResultados, "pantallas");

    static string P(string id) => $"[data-prueba='{id}']";

    /// Recorre las pantallas del menú y guarda una foto de cada una en paridad-resultados/pantallas/.
    public async Task FotografiarPantallasAsync()
    {
        Directory.CreateDirectory(Fotos);
        await EntrarAsync();
        foreach (var ruta in Pantallas)
        {
            await AbrirAsync(ruta);
            var nombre = ruta.Length == 0 ? "inicio" : ruta;
            await pagina.ScreenshotAsync(new() { Path = Path.Combine(Fotos, $"{nombre}.png"), FullPage = true });
        }
    }

    /// Las pantallas piden sesión: entra por /entrar con el mismo usuario que usa en el legado (specs/acceso.md).
    async Task EntrarAsync()
    {
        await pagina.GotoAsync($"{cfg.WebUrl}/entrar");
        await pagina.FillAsync(P("usuario"), cfg.Usuario);
        await pagina.FillAsync(P("clave"), cfg.Clave);
        await pagina.ClickAsync(P("entrar"));
        await pagina.WaitForSelectorAsync($"{P("usuario-actual")}, {P("error")}", new() { Timeout = 15000 });
        if (await pagina.Locator(P("error")).CountAsync() > 0)
            throw new InvalidOperationException(
                $"El sistema nuevo no dejó entrar a «{cfg.Usuario}» (LEGADO_USUARIO y LEGADO_CLAVE): " +
                (await pagina.TextContentAsync(P("error")))?.Trim());
    }

    public async Task<Resultado> FacturarAsync(Escenario e)
    {
        await AbrirAsync("pedidos/nuevo");
        await pagina.SelectOptionAsync(P("cliente"), e.Cliente);
        var lineas = pagina.Locator($"{P("lineas")} tbody tr");
        foreach (var l in e.Lineas)
        {
            var antes = await lineas.CountAsync();
            await pagina.SelectOptionAsync(P("producto"), l.Producto);
            await pagina.FillAsync(P("cantidad"), l.Cantidad.ToString(CultureInfo.InvariantCulture));
            await pagina.ClickAsync(P("agregar-linea"));
            await Assertions.Expect(lineas).ToHaveCountAsync(antes + 1);
        }

        await pagina.ClickAsync(P("guardar-pedido"));
        var rutaPedido = new Regex(@"/pedidos/(?!nuevo$)([^/]+)$"); // «nuevo» es el formulario, no un número.
        await pagina.WaitForURLAsync(rutaPedido, new() { Timeout = 15000 });
        var numeroPedido = Uri.UnescapeDataString(rutaPedido.Match(pagina.Url).Groups[1].Value);
        await pagina.WaitForSelectorAsync(P("facturar"));

        // El tiempo del front se mide desde «Facturar» hasta ver el número de la factura.
        var reloj = Stopwatch.StartNew();
        await pagina.ClickAsync(P("facturar"));
        await pagina.WaitForSelectorAsync(P("numero-factura"), new() { Timeout = 15000 });
        reloj.Stop();

        var numero = (await pagina.TextContentAsync(P("numero-factura")))?.Trim();
        await pagina.ScreenshotAsync(new() { Path = Path.Combine(Fotos, $"factura-{e.Id}.png"), FullPage = true });
        var tieneImprimir = await pagina.Locator(P("imprimir")).CountAsync() > 0;
        return new Resultado(await ValorAsync("subtotal"), await ValorAsync("iva"), await ValorAsync("total"),
            numero, (await pagina.TextContentAsync(P("estado-pedido")))?.Trim(), reloj.ElapsedMilliseconds)
        {
            NumeroPedido = numeroPedido, NombreCliente = tieneImprimir ? null : "sin botón imprimir",
        };
    }

    /// Abre /pedidos/{numero}/imprimir o /facturas/{numero}/imprimir como lo hace el botón «Imprimir»,
    /// la ve como en papel (media print), guarda un PDF en paridad-resultados/impresion/ y revisa sus datos
    /// contra lo que el sistema nuevo calculó y el cliente del legado (los dos leen la misma base).
    public async Task<Impreso> ImprimirAsync(string tipo, Resultado nuevo, string? clienteLegado, Escenario e, string carpeta)
    {
        var numero = tipo == "factura" ? nuevo.NumeroFactura : nuevo.NumeroPedido;
        var recurso = (tipo == "factura" ? "facturas/" : "pedidos/") + Uri.EscapeDataString(numero ?? "");
        var ruta = recurso + "/imprimir";
        await pagina.GotoAsync($"{cfg.WebUrl}/{ruta}");
        try { await pagina.WaitForSelectorAsync(P("documento"), new() { Timeout = 15000 }); }
        catch (TimeoutException) { return new Impreso("-", $"la página /{ruta} con data-prueba=\"documento\""); }

        await pagina.EmulateMediaAsync(new() { Media = Media.Print });
        Directory.CreateDirectory(carpeta);
        var archivo = Path.Combine(carpeta, $"nuevo-{tipo}-{e.Id}.pdf");
        if (cfg.Visible) // Con el navegador visible no se puede generar PDF: queda una foto.
            await pagina.ScreenshotAsync(new() { Path = archivo = Path.ChangeExtension(archivo, ".png"), FullPage = true });
        else
            await pagina.PdfAsync(new() { Path = archivo, Format = "A4", PrintBackground = true });

        var lineas = new List<string>();
        foreach (var l in await pagina.Locator(P("doc-linea")).AllAsync())
            lineas.Add($"{await l.GetAttributeAsync("data-codigo")}x{await l.GetAttributeAsync("data-cantidad")}");
        var faltan = new List<string>();
        if ((await pagina.TextContentAsync(P("doc-numero")))?.Trim() != numero) faltan.Add("número");
        if (Revision.Plano(await pagina.TextContentAsync(P("doc-cliente"))) != Revision.Plano(clienteLegado)) faltan.Add("cliente");
        foreach (var l in e.Lineas)
            if (!lineas.Contains($"{l.Producto}x{l.Cantidad.ToString(CultureInfo.InvariantCulture)}")) faltan.Add($"producto {l.Producto}");
        // CA-P14, CA-P15: el subtotal impreso es la suma de las líneas; con IVA incluido es el total. Lo dice el API, no la página.
        var detalle = await pagina.APIRequest.GetAsync($"{cfg.NuevoUrl}/api/{recurso}",
            new() { Headers = new Dictionary<string, string> { ["X-Api-Key"] = cfg.ClaveApi } });
        if (!detalle.Ok) throw new InvalidOperationException($"GET /api/{recurso} respondió {detalle.Status}.");
        var subtotalImpreso = (await detalle.JsonAsync())!.Value.GetProperty("ivaIncluido").GetBoolean() ? nuevo.Total : nuevo.Subtotal;
        foreach (var (id, valor) in new[] { ("doc-subtotal", subtotalImpreso), ("doc-iva", nuevo.Iva), ("doc-total", nuevo.Total) })
            if (await pagina.GetAttributeAsync(P(id), "data-valor") is not { } v
                || Math.Round(decimal.Parse(v, CultureInfo.InvariantCulture), 2) != valor) faltan.Add(id.Replace("doc-", ""));
        if (await pagina.Locator(P("menu-inicio")).IsVisibleAsync()) faltan.Add("ocultar el menú al imprimir");
        if (tipo == "factura" && nuevo.NombreCliente is { } aviso) faltan.Add(aviso);
        await pagina.EmulateMediaAsync(new() { Media = Media.Screen });
        return new Impreso(archivo, faltan.Count == 0 ? null : string.Join(", ", faltan));
    }

    async Task AbrirAsync(string ruta)
    {
        await pagina.GotoAsync($"{cfg.WebUrl}/{ruta}");
        // Blazor Server: hasta que el circuito está conectado los clics no hacen nada (CA-P13).
        await pagina.WaitForSelectorAsync(P("lista"), new() { State = WaitForSelectorState.Attached, Timeout = 15000 });
    }

    async Task<decimal> ValorAsync(string id)
    {
        var texto = await pagina.GetAttributeAsync(P(id), "data-valor")
            ?? throw new InvalidOperationException($"La pantalla no tiene data-valor en {P(id)} (specs/pantallas.md).");
        return Math.Round(decimal.Parse(texto, CultureInfo.InvariantCulture), 2);
    }
}
