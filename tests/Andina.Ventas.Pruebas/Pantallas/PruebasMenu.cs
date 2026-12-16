using Andina.Ventas.Web.Components.Layout;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasMenu : ContextoPantalla
{
    [Theory]
    [InlineData("", "menu-inicio", "Inicio")]
    [InlineData("clientes", "menu-clientes", "Clientes")]
    [InlineData("productos", "menu-productos", "Productos")]
    [InlineData("pedidos", "menu-pedidos", "Pedidos")]
    [InlineData("pedidos/nuevo", "menu-pedidos", "Pedidos")]
    [InlineData("facturas/001-001-000000005", "menu-facturas", "Facturas")]
    public void CAP01_ElMenuTraeLasCincoOpcionesYMarcaLaActual(string ruta, string actual, string pantalla)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(ruta);

        var cut = Render<MainLayout>(p => p.Add(l => l.Body, (RenderFragment)(b => b.AddContent(0, "contenido"))));

        Assert.Contains("Comercial Andina", cut.Find("header").TextContent);
        Assert.Equal(pantalla, cut.Find(".migas [data-miga-actual]").TextContent);
        Assert.Equal(
            ["menu-inicio", "menu-clientes", "menu-productos", "menu-pedidos", "menu-facturas"],
            cut.FindAll("nav a").Select(a => a.GetAttribute("data-prueba")));
        Assert.Equal(
            ["Inicio", "Clientes", "Productos", "Pedidos", "Facturas"],
            cut.FindAll("nav a").Select(a => a.TextContent.Trim()));
        var marcada = Assert.Single(cut.FindAll("[aria-current]"));
        Assert.Equal("page", marcada.GetAttribute("aria-current"));
        Assert.Equal(actual, marcada.GetAttribute("data-prueba"));
    }

    [Fact]
    public void CAP01_ElMenuMuestraSoloLasOpcionesPermitidas()
    {
        var cut = Render<MenuPrincipal>(p => p.Add(m => m.Permitidas, ["inicio", "pedidos"]));

        Assert.Equal(["menu-inicio", "menu-pedidos"], cut.FindAll("nav a").Select(a => a.GetAttribute("data-prueba")));
    }
}
