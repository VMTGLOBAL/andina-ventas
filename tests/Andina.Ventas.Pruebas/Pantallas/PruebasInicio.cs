using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasInicio : ContextoPantalla
{
    static PedidoResumenApi Pedido(string numero, string estado) =>
        new(numero, "3", "Ferretería & Pinturas", Hoy, estado, 34.50m);

    static FacturaResumenApi Factura(string numero, DateOnly fecha, decimal total) =>
        new(numero, "PED-00004", "Ferretería & Pinturas", fecha, total);

    [Fact]
    public void CAP02_InicioMuestraPendientesFacturadoHoyYUltimaFactura()
    {
        Api.Pedidos.AddRange([
            Pedido("PED-00009", "Facturado"),
            Pedido("PED-00008", "Pendiente"),
            Pedido("PED-00007", "Entregado"),
            Pedido("PED-00006", "Pendiente"),
            Pedido("PED-00005", "Pendiente"),
        ]);
        // El API las entrega de la más nueva a la más vieja.
        Api.Facturas.AddRange([
            Factura("001-001-000000007", Hoy, 34.50m),
            Factura("001-001-000000006", Hoy, 10.00m),
            Factura("001-001-000000005", Hoy.AddDays(-1), 99.00m),
        ]);

        var cut = Render<Inicio>();

        Assert.Equal("3", cut.Find("[data-prueba='indicador-pedidos-pendientes']").TextContent.Trim());
        var facturado = cut.Find("[data-prueba='indicador-facturado-hoy']");
        Assert.Equal("$ 44,50", facturado.TextContent.Trim());
        Assert.Equal("44.50", facturado.GetAttribute("data-valor"));
        Assert.Equal("001-001-000000007", cut.Find("[data-prueba='ultima-factura']").TextContent.Trim());

        // «Por facturar»: los que todavía no tienen factura, con el botón «Nuevo pedido» arriba.
        Assert.Equal(
            ["PED-00008", "PED-00007", "PED-00006", "PED-00005"],
            cut.FindAll("tbody tr td:first-child").Select(td => td.TextContent.Trim()));
        Assert.Equal("Nuevo pedido", cut.Find("a[href='/pedidos/nuevo']").TextContent.Trim());
    }

    [Fact]
    public void CAP02_SiElApiFallaSeMuestraElAvisoYNoHayCifrasInventadas()
    {
        Api.Caido = "No se pudo conectar con el API";

        var cut = Render<Inicio>();

        Assert.Equal("No se pudo conectar con el API", cut.Find("[role='alert']").TextContent.Trim());
        Assert.Equal("—", cut.Find("[data-prueba='indicador-pedidos-pendientes']").TextContent.Trim());
        Assert.Empty(cut.FindAll("[data-valor]"));
    }
}
