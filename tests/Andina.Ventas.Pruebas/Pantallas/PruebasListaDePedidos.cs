using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasListaDePedidos : ContextoPantalla
{
    static PedidoResumenApi Pedido(string numero, DateOnly fecha, string estado) =>
        new(numero, "3", "Ferretería & Pinturas", fecha, estado, 34.50m);

    [Fact]
    public void CAP05_LosPedidosSeListanDelMasNuevoAlMasViejo()
    {
        Api.Pedidos.AddRange([
            Pedido("PED-00005", Hoy.AddDays(-2), "Facturado"),
            Pedido("PED-00007", Hoy, "Pendiente"),
            Pedido("PED-00006", Hoy.AddDays(-1), "Entregado"),
        ]);

        var cut = Render<ListaPedidos>();

        var filas = cut.FindAll("[data-prueba='tabla-pedidos'] tbody tr")
            .Select(tr => tr.QuerySelectorAll("td").Select(td => td.TextContent.Trim()).ToArray())
            .ToList();
        Assert.Equal(["PED-00007", "PED-00006", "PED-00005"], filas.Select(f => f[0]));
        Assert.Equal(["PED-00007", "Ferretería & Pinturas", "14/12/2026", "Pendiente", "$ 34,50"], filas[0]);
        Assert.Equal(["Pendiente", "Entregado", "Facturado"],
            cut.FindAll("tbody .insignia").Select(i => i.TextContent.Trim()));
        Assert.Equal("/pedidos/PED-00007", cut.Find("tbody a").GetAttribute("href"));
        var nuevo = Assert.Single(cut.FindAll("[data-prueba='nuevo-pedido']"));
        Assert.Equal("/pedidos/nuevo", nuevo.GetAttribute("href"));
    }

    [Fact]
    public void CAP05_SinPedidosMuestraElEstadoVacioConElEnlace()
    {
        var cut = Render<ListaPedidos>();

        Assert.Contains("Aún no hay pedidos.", cut.Find(".estado-vacio").TextContent);
        var enlace = Assert.Single(cut.FindAll("[data-prueba='nuevo-pedido']"));
        Assert.Equal("Crea el primero", enlace.TextContent.Trim());
        Assert.Equal("/pedidos/nuevo", enlace.GetAttribute("href"));
        Assert.Empty(cut.FindAll("table"));
    }
}
