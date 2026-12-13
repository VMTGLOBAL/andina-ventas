using System.Reflection;
using Andina.Ventas.Web.Components.Layout;
using Andina.Ventas.Web.Components.Pantallas;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasImpresion : PruebaPantalla
{
    // Las páginas de impresión se dibujan sin circuito.
    public PruebasImpresion() => Interactivo(false);

    static void RevisarDocumento(IRenderedComponent<IComponent> vista, string titulo, string numero)
    {
        var documento = vista.Find(P("documento"));
        Assert.Contains("Comercial Andina", documento.TextContent);
        Assert.Contains($"{titulo} {numero}", documento.QuerySelector("h1")!.TextContent);
        Assert.Equal(numero, vista.Find(P("doc-numero")).TextContent);
        Assert.Equal("12/12/2026", vista.Find(P("doc-fecha")).TextContent);
        Assert.Equal("Ferretería & Pinturas", vista.Find(P("doc-cliente")).TextContent);

        var lineas = vista.FindAll(P("doc-linea"));
        Assert.Equal(["ACE-001x3", "MON-24x1"],
            lineas.Select(l => $"{l.GetAttribute("data-codigo")}x{l.GetAttribute("data-cantidad")}"));
        Assert.Equal(["ACE-001", "Aceite de motor", "3", "$ 10,00", "$ 30,00"],
            lineas[0].Children.Select(c => c.TextContent.Trim()));

        Assert.Equal(["1248.39", "187.26", "1435.65"],
            new[] { "doc-subtotal", "doc-iva", "doc-total" }.Select(id => vista.Find(P(id)).GetAttribute("data-valor")));
        Assert.Contains("IVA 15 %", documento.TextContent);
    }

    [Fact]
    public void CAP14_ImprimirLaFacturaAbreElDocumentoCompleto()
    {
        Api.DetallesFactura.Add(Documentos.Factura());

        Interactivo(true);
        var detalle = Render<FacturaDetallePantalla>(p => p.Add(d => d.Numero, "001-001-000000005"));
        Assert.Equal("/facturas/001-001-000000005/imprimir", detalle.Find(P("imprimir")).GetAttribute("href"));

        Interactivo(false);
        var vista = Render<FacturaImprimir>(p => p.Add(d => d.Numero, "001-001-000000005"));
        RevisarDocumento(vista, "Factura", "001-001-000000005");
    }

    [Fact]
    public void CAP14_LaListaDeFacturasLlevaAlDetalle()
    {
        Api.Facturas.AddRange(
        [
            new("001-001-000000005", "PED-00004", "Ferretería & Pinturas", Hoy.AddDays(-1), 34.50m),
            new("001-001-000000006", "PED-00005", "María José Ñaupari", Hoy, 1234.50m),
        ]);

        var vista = Render<Andina.Ventas.Web.Components.Pantallas.Facturas>();

        var filas = vista.FindAll($"{P("tabla-facturas")} tbody tr");
        Assert.Equal(["001-001-000000006", "María José Ñaupari", "12/12/2026", "$ 1.234,50"],
            filas[0].Children.Select(c => c.TextContent.Trim()));
        Assert.Equal("/facturas/001-001-000000006", filas[0].QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    public void CAP15_ImprimirElPedidoAbreElDocumentoTituladoPedido()
    {
        Api.DetallesPedido.Add(Documentos.Pedido());

        Interactivo(true);
        var detalle = Render<PedidoDetallePantalla>(p => p.Add(d => d.Numero, "PED-00004"));
        Assert.Equal("/pedidos/PED-00004/imprimir", detalle.Find(P("imprimir")).GetAttribute("href"));

        Interactivo(false);
        var vista = Render<PedidoImprimir>(p => p.Add(d => d.Numero, "PED-00004"));
        RevisarDocumento(vista, "Pedido", "PED-00004");
    }

    [Theory]
    [InlineData(typeof(PedidoImprimir))]
    [InlineData(typeof(FacturaImprimir))]
    public void CAP16_LaPaginaEsEstaticaYSinMenu(Type pagina)
    {
        Assert.Empty(pagina.GetCustomAttributes<RenderModeAttribute>());
        Assert.Equal(typeof(LayoutImpresion), pagina.GetCustomAttribute<LayoutAttribute>()?.LayoutType);

        var layout = Render<LayoutImpresion>(p => p.Add(l => l.Body, b => b.AddMarkupContent(0, "<p>x</p>")));
        Assert.Empty(layout.FindAll("nav, header"));
    }

    [Fact]
    public void CAP16_AlImprimirEsA4EnNegroSobreBlancoYSinBotones()
    {
        var css = Web("wwwroot", "app.css");
        Assert.Matches(@"@page\s*\{\s*size:\s*A4;\s*margin:\s*15mm;", css);
        var impresion = css[css.IndexOf("@media print", StringComparison.Ordinal)..];
        Assert.Matches(@"--texto:\s*#000000", impresion);
        Assert.Matches(@"--superficie:\s*#ffffff", impresion);
        Assert.Matches(@"--sombra:\s*none", impresion);
        Assert.Matches(@"\.solo-pantalla[^{]*\{\s*display:\s*none", impresion);
        Assert.Matches(@"break-inside:\s*avoid", impresion);

        // El botón llama a window.print() con JavaScript, sin circuito.
        Assert.Contains("window.print()", Web("wwwroot", "imprimir.js"));
        Assert.Contains("imprimir.js", Web("Components", "App.razor"));
        Api.DetallesPedido.Add(Documentos.Pedido());
        var boton = Render<PedidoImprimir>(p => p.Add(d => d.Numero, "PED-00004")).Find(".solo-pantalla button");
        Assert.True(boton.HasAttribute("data-imprimir"));
        Assert.Equal("Imprimir", boton.TextContent);
    }

    static string Web(params string[] ruta)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Andina.Ventas.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine([dir!.FullName, "src", "Andina.Ventas.Web", .. ruta]));
    }
}
