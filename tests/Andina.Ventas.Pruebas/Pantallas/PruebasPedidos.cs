using Andina.Ventas.Web.Components.Pantallas;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasPedidos : PruebaPantalla
{
    [Fact]
    public void CAP05_SeListanDelMasNuevoAlMasViejoConEstadoYTotal()
    {
        Api.Pedidos.AddRange(
        [
            new("PED-00002", "1", "María José Ñaupari", Hoy.AddDays(-2), "Facturado", 10.00m),
            new("PED-00005", "3", "Ferretería & Pinturas", Hoy, "Pendiente", 1234.50m),
            new("PED-00004", "2", "Distribuidora Los Andes S.A.", Hoy, "Entregado", 12.00m),
            new("PED-00003", "1", "María José Ñaupari", Hoy.AddDays(-1), "Pendiente", 8.00m),
        ]);

        var vista = Render<Andina.Ventas.Web.Components.Pantallas.Pedidos>();

        var filas = vista.FindAll($"{P("tabla-pedidos")} tbody tr");
        Assert.Equal(["PED-00005", "PED-00004", "PED-00003", "PED-00002"],
            filas.Select(f => f.Children[0].TextContent.Trim()));
        Assert.Equal(["PED-00005", "Ferretería & Pinturas", "12/12/2026", "Pendiente", "$ 1.234,50"],
            filas[0].Children.Select(c => c.TextContent.Trim()));
        Assert.Equal("Entregado", filas[1].QuerySelector(".insignia")!.TextContent);
        Assert.Equal("/pedidos/PED-00005", filas[0].QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal("/pedidos/nuevo", vista.Find(P("nuevo-pedido")).GetAttribute("href"));
    }

    [Fact]
    public void CAP05_SinPedidosMuestraElEstadoVacioConElEnlace()
    {
        var vista = Render<Andina.Ventas.Web.Components.Pantallas.Pedidos>();

        Assert.Equal("Aún no hay pedidos. Crea el primero.", vista.Find(".estado-vacio").TextContent.Trim());
        var enlace = Assert.Single(vista.FindAll(P("nuevo-pedido")));
        Assert.Equal("Crea el primero", enlace.TextContent);
        Assert.Equal("/pedidos/nuevo", enlace.GetAttribute("href"));
    }
}
