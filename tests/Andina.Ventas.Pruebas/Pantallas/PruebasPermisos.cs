using Andina.Ventas.Web.Components.Layout;
using Andina.Ventas.Web.Components.Pantallas;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasPermisos : PruebaPantalla
{
    [Theory]
    [InlineData("facturas")]
    [InlineData("facturas/001-001-000000005")]
    public void CA13_SinFacturasNoSaleEnElMenuNiSeAbre(string ruta)
    {
        Usuario(menu: ["inicio", "clientes", "productos", "pedidos"], acciones: []);
        Services.GetRequiredService<NavigationManager>().NavigateTo(ruta);

        var vista = Render<MainLayout>(p => p.Add(l => l.Body, b => b.AddMarkupContent(0, "<p id='cuerpo'>x</p>")));

        Assert.Equal(["menu-inicio", "menu-clientes", "menu-productos", "menu-pedidos"],
            vista.FindAll("nav a").Select(a => a.GetAttribute("data-prueba")));
        Assert.Equal("No tienes permiso para esta opción", vista.Find("main [role='alert']").TextContent);
        Assert.Empty(vista.FindAll("#cuerpo"));
    }

    [Theory]
    [InlineData(new[] { "entregar", "facturar" }, 1, 1)]
    [InlineData(new[] { "entregar" }, 1, 0)]
    [InlineData(new[] { "facturar" }, 0, 1)]
    [InlineData(new string[0], 0, 0)]
    public void CA14_SinLaAccionNoSeVeElBoton(string[] acciones, int entregar, int facturar)
    {
        Usuario(menu: ["inicio", "pedidos"], acciones);
        Api.DetallesPedido.Add(Documentos.Pedido());

        var vista = Render<PedidoDetallePantalla>(p => p.Add(d => d.Numero, "PED-00004"));

        Assert.Equal(entregar, vista.FindAll(P("entregar")).Count);
        Assert.Equal(facturar, vista.FindAll(P("facturar")).Count);
    }
}
