using Andina.Ventas.Web.Components.Layout;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasMenu : PruebaPantalla
{
    static readonly string[] Opciones = ["inicio", "clientes", "productos", "pedidos", "facturas"];

    [Theory]
    [InlineData("", "inicio", "Inicio")]
    [InlineData("clientes", "clientes", "Clientes")]
    [InlineData("productos", "productos", "Productos")]
    [InlineData("pedidos/nuevo", "pedidos", "Pedidos")]
    [InlineData("facturas/001-001-000000005", "facturas", "Facturas")]
    public void CAP01_BarraYMenuConLasCincoOpcionesYLaActualMarcada(string ruta, string actual, string pantalla)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(ruta);

        var vista = Render<MainLayout>(p => p.Add(l => l.Body, b => b.AddMarkupContent(0, "<p>contenido</p>")));

        Assert.Contains("Comercial Andina", vista.Find("header").TextContent);
        Assert.Contains(pantalla, vista.Find("header").TextContent);
        var menu = vista.FindAll("nav a");
        Assert.Equal(Opciones.Select(o => $"menu-{o}"), menu.Select(a => a.GetAttribute("data-prueba")));
        Assert.Equal(["Inicio", "Clientes", "Productos", "Pedidos", "Facturas"], menu.Select(a => a.TextContent.Trim()));
        var marcada = Assert.Single(menu, a => a.GetAttribute("aria-current") == "page");
        Assert.Equal($"menu-{actual}", marcada.GetAttribute("data-prueba"));
    }
}
