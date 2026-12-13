using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Components.Ui;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasComponentes : PruebaPantalla
{
    [Fact]
    public void CAP11_MontoConFormatoDeEcuadorYValorInvariante()
    {
        var monto = Render<Monto>(p => p.Add(m => m.Valor, 1234.5m)).Find("[data-valor]");

        Assert.Equal("$ 1.234,50", monto.TextContent);
        Assert.Equal("1234.50", monto.GetAttribute("data-valor"));
    }

    // La parte de navegador de CA-P13 la prueba la paridad con Playwright.
    [Theory]
    [InlineData(typeof(Inicio))]
    [InlineData(typeof(Clientes))]
    [InlineData(typeof(Productos))]
    public void CAP13_LaMarcaListaSoloApareceConElCircuitoInteractivo(Type pantalla)
    {
        RenderFragment fragmento = b =>
        {
            b.OpenComponent(0, pantalla);
            b.CloseComponent();
        };

        Interactivo(false);
        Assert.Empty(Render(fragmento).FindAll(P("lista")));

        Interactivo(true);
        Assert.Single(Render(fragmento).FindAll(P("lista")));
    }
}
