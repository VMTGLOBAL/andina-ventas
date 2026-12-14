using System.Reflection;
using Andina.Ventas.Web.Components.Layout;
using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasImpresion : ContextoPantalla
{
    public PruebasImpresion() => Circuito(interactivo: false);

    // DOR-01: IVA incluido, así que la suma de las líneas (67,32) no es total − IVA (63,24).
    static readonly LineaApi[] LineasDor01 =
    [
        new("LIB-CONT", "Libro contable", "und", 2.00m, 18.00m, 0m, 36.00m),
        new("PAP-A4", "Papel A4", "resma", 3.00m, 5.75m, 0m, 17.25m),
        new("MOU-INAL", "Mouse inalámbrico", "und", 1.00m, 14.07m, 0m, 14.07m),
    ];

    static string Dato(IRenderedComponent<IComponent> cut, string dato) =>
        cut.Find($"[data-prueba='{dato}']").TextContent.Trim();

    static string Valor(IRenderedComponent<IComponent> cut, string dato) =>
        cut.Find($"[data-prueba='{dato}']").GetAttribute("data-valor")!;

    static List<string[]> Filas(IRenderedComponent<IComponent> cut) =>
        cut.FindAll("[data-prueba='doc-linea']")
            .Select(tr => tr.QuerySelectorAll("td").Select(td => td.TextContent.Trim()).ToArray())
            .ToList();

    [Fact]
    public void CAP14_LaFacturaImpresaLlevaLosValoresDelPdfDelLegado()
    {
        Api.DetallesFactura.Add(new FacturaDetalleApi("001-001-000000003", "PED-00003", "María José Ñaupari",
            new DateOnly(2026, 12, 2), 67.32m, 63.24m, 4.08m, true, 67.32m, "Facturado", LineasDor01));

        var cut = Render<ImprimirFactura>(p => p.Add(d => d.Numero, "001-001-000000003"));

        var documento = cut.Find("[data-prueba='documento']").TextContent;
        Assert.Contains("Comercial Andina", documento);
        Assert.Contains("Factura", cut.Find("h1").TextContent);
        Assert.Equal("001-001-000000003", Dato(cut, "doc-numero"));
        Assert.Equal("02/12/2026", Dato(cut, "doc-fecha"));
        Assert.Equal("María José Ñaupari", Dato(cut, "doc-cliente"));
        Assert.Equal(["Código", "Descripción", "Cantidad", "Unidad", "Precio", "Descuento", "Importe"],
            cut.FindAll("th").Select(th => th.TextContent.Trim()));
        Assert.Equal(["PAP-A4", "Papel A4", "3", "resma", "$ 5,75", "", "$ 17,25"], Filas(cut)[1]);
        Assert.Equal(["LIB-CONT", "PAP-A4", "MOU-INAL"],
            cut.FindAll("[data-prueba='doc-linea']").Select(tr => tr.GetAttribute("data-codigo")!));
        Assert.Equal(["2", "3", "1"],
            cut.FindAll("[data-prueba='doc-linea']").Select(tr => tr.GetAttribute("data-cantidad")!));
        Assert.Equal(("67.32", "4.08", "67.32"), (Valor(cut, "doc-subtotal"), Valor(cut, "doc-iva"), Valor(cut, "doc-total")));
        Assert.Contains("IVA 15 % incluido", documento);
        Assert.Contains("Subtotal", documento);
        Assert.Contains("Total", documento);
    }

    [Fact]
    public void CAP15_ElPedidoImpresoSigueLasMismasReglas()
    {
        Api.DetallesPedido.Add(new PedidoDetalleApi("PED-00002", "2", "Distribuidora Los Andes S.A.", Hoy, "Pendiente",
            95.00m, [new("TEC-USB", "Teclado USB", "und", 2.5m, 40.00m, 0.05m, 95.00m)], 95.00m, 0m, false, 95.00m, 1));

        var cut = Render<ImprimirPedido>(p => p.Add(d => d.Numero, "PED-00002"));

        Assert.Contains("Pedido", cut.Find("h1").TextContent);
        Assert.Equal("PED-00002", Dato(cut, "doc-numero"));
        Assert.Equal("14/12/2026", Dato(cut, "doc-fecha"));
        Assert.Equal("Distribuidora Los Andes S.A.", Dato(cut, "doc-cliente"));
        Assert.Equal(["TEC-USB", "Teclado USB", "2,5", "und", "$ 40,00", "5,00 %", "$ 95,00"], Filas(cut)[0]);
        Assert.Equal("2.5", cut.Find("[data-prueba='doc-linea']").GetAttribute("data-cantidad"));
        // La línea del IVA sale aunque sea 0.
        Assert.Equal("0.00", Valor(cut, "doc-iva"));
        var documento = cut.Find("[data-prueba='documento']").TextContent;
        Assert.Contains("IVA 15 %", documento);
        Assert.DoesNotContain("incluido", documento);
    }

    [Fact]
    public void CAP14_UnaFacturaQueNoExisteNoPintaElDocumento()
    {
        var cut = Render<ImprimirFactura>(p => p.Add(d => d.Numero, "no-existe"));

        Assert.Empty(cut.FindAll("[data-prueba='documento']"));
        Assert.Equal("No existe", cut.Find("[role='alert']").TextContent.Trim());
    }

    [Theory]
    [InlineData(typeof(ImprimirPedido), "/pedidos/{Numero}/imprimir")]
    [InlineData(typeof(ImprimirFactura), "/facturas/{Numero}/imprimir")]
    public void CAP16_LasPaginasDeImpresionSonEstaticasYSinMenu(Type pagina, string ruta)
    {
        Assert.Equal(ruta, pagina.GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.Empty(pagina.GetCustomAttributes<RenderModeAttribute>(inherit: true));
        Assert.Equal(typeof(LayoutImpresion), pagina.GetCustomAttribute<LayoutAttribute>()!.LayoutType);
    }

    [Fact]
    public void CAP16_ElLayoutDeImpresionNoTraeMenuNiBarraYElBotonSoloSaleEnPantalla()
    {
        var layout = Render<LayoutImpresion>(p => p.Add(l => l.Body, (RenderFragment)(b => b.AddContent(0, "hoja"))));
        Assert.Empty(layout.FindAll("nav, header, [data-prueba^='menu-']"));

        Api.DetallesFactura.Add(new FacturaDetalleApi("1", "PED-00003", "Cliente", Hoy, 67.32m, 63.24m, 4.08m, true,
            67.32m, "Facturado", LineasDor01));
        var cut = Render<ImprimirFactura>(p => p.Add(d => d.Numero, "1"));

        var boton = cut.Find(".no-imprimir button[data-imprimir]");
        Assert.Equal("Imprimir", boton.TextContent.Trim());
        Assert.Empty(cut.FindAll("[data-prueba='documento'] button"));
        Assert.Empty(cut.FindAll("[data-prueba='lista']"));
    }

    [Fact]
    public void CAP16_LaHojaEsA4NegroSobreBlancoYElBotonImprime()
    {
        var web = Path.Combine(Raiz(), "src", "Andina.Ventas.Web");
        var css = File.ReadAllText(Path.Combine(web, "wwwroot", "app.css"));
        var impresion = css[css.IndexOf("@media print", StringComparison.Ordinal)..];

        Assert.Contains("size: A4", css);
        Assert.Contains("margin: 15mm", css);
        Assert.Contains("--texto: black", impresion);
        Assert.Contains("--superficie: white", impresion);
        Assert.Contains("break-inside: avoid", impresion);
        Assert.Contains(".no-imprimir", impresion);
        Assert.Contains("window.print()", File.ReadAllText(Path.Combine(web, "wwwroot", "imprimir.js")));
        Assert.Contains("imprimir.js", File.ReadAllText(Path.Combine(web, "Components", "App.razor")));
    }

    static string Raiz()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Andina.Ventas.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }
}
