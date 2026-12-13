using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasInicio : PruebaPantalla
{
    [Fact]
    public void CAP02_InicioMuestraPendientesFacturadoHoyYUltimaFactura()
    {
        Api.Pedidos.AddRange(
        [
            new("PED-00005", "3", "Ferretería & Pinturas", Hoy, "Pendiente", 34.50m),
            new("PED-00004", "2", "Distribuidora Los Andes S.A.", Hoy, "Pendiente", 12.00m),
            new("PED-00003", "1", "María José Ñaupari", Hoy.AddDays(-1), "Pendiente", 8.00m),
            new("PED-00002", "1", "María José Ñaupari", Hoy.AddDays(-1), "Facturado", 10.00m),
        ]);
        // De la más nueva a la más vieja, como las entrega el API.
        Api.Facturas.AddRange(
        [
            new("001-001-000000007", "PED-00002", "María José Ñaupari", Hoy, 34.50m),
            new("001-001-000000006", "PED-00001", "Distribuidora Los Andes S.A.", Hoy, 10.00m),
            new("001-001-000000005", "PED-00000", "Distribuidora Los Andes S.A.", Hoy.AddDays(-1), 99.00m),
        ]);

        var vista = Render<Inicio>();

        Assert.Equal("3", vista.Find(P("indicador-pedidos-pendientes")).TextContent.Trim());
        var facturado = vista.Find(P("indicador-facturado-hoy"));
        Assert.Equal("$ 44,50", facturado.TextContent.Trim());
        Assert.Equal("44.50", facturado.GetAttribute("data-valor"));
        Assert.Equal("001-001-000000007", vista.Find(P("ultima-factura")).TextContent.Trim());
    }
}
