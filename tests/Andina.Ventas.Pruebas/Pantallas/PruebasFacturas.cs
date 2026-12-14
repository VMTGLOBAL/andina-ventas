using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

/// Lista y detalle de facturas: la pantalla a la que llega CA-P10.
public class PruebasPantallasDeFacturas : ContextoPantalla
{
    [Fact]
    public void CAP10_ElDetalleDeLaFacturaMuestraElNumeroYElEstadoFacturado()
    {
        Api.DetallesFactura.Add(new FacturaDetalleApi("001-001-000000005", "PED-00004", "Ferretería & Pinturas", Hoy,
            67.32m, 63.24m, 4.08m, true, 67.32m, "Facturado",
            [new("PAP-A4", "Papel A4", "resma", 3m, 5.75m, 0m, 17.25m)]));

        var cut = Render<DetalleFactura>(p => p.Add(d => d.Numero, "001-001-000000005"));

        Assert.Equal("001-001-000000005", cut.Find("[data-prueba='numero-factura']").TextContent.Trim());
        Assert.Equal("Facturado", cut.Find("[data-prueba='estado-pedido']").TextContent.Trim());
        // En pantalla el subtotal es total − IVA, no la suma de las líneas.
        Assert.Equal(["63.24", "4.08", "67.32"], new[] { "subtotal", "iva", "total" }
            .Select(id => cut.Find($"[data-prueba='{id}']").GetAttribute("data-valor")!));
        Assert.Equal("/facturas/001-001-000000005/imprimir", cut.Find("[data-prueba='imprimir']").GetAttribute("href"));
        Assert.Equal("/pedidos/PED-00004", cut.Find(".datos a").GetAttribute("href"));
        Formularios.Revisar(cut.Nodes);
    }

    [Fact]
    public void CAP10_LaFacturaNuevaSaleEnLaListaDeFacturas()
    {
        Api.Facturas.AddRange([
            new("001-001-000000004", "PED-00003", "Comercial Norte", Hoy.AddDays(-1), 10m),
            new("001-001-000000005", "PED-00004", "Ferretería & Pinturas", Hoy, 34.50m),
        ]);

        var cut = Render<ListaFacturas>();

        var filas = cut.FindAll("[data-prueba='tabla-facturas'] tbody tr")
            .Select(tr => tr.QuerySelectorAll("td").Select(td => td.TextContent.Trim()).ToArray())
            .ToList();
        Assert.Equal(["001-001-000000005", "Ferretería & Pinturas", "14/12/2026", "$ 34,50"], filas[0]);
        Assert.Equal("001-001-000000004", filas[1][0]);
        Assert.Equal("/facturas/001-001-000000005", cut.Find("tbody a").GetAttribute("href"));
    }
}
