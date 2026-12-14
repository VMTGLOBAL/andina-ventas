using System.Globalization;
using Andina.Ventas.Web.Components.Ui;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasMonto : ContextoPantalla
{
    [Theory]
    [InlineData("es-EC")]
    [InlineData("en-US")]
    public void CAP11_ElMontoSeVeEnEsEcYLlevaElValorInvariante(string culturaDelServidor)
    {
        var anterior = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culturaDelServidor);

            var cut = Render<Monto>(p => p.Add(m => m.Valor, 1234.5m).AddUnmatched("data-prueba", "total"));

            var span = cut.Find("[data-prueba='total']");
            Assert.Equal("$ 1.234,50", span.TextContent);
            Assert.Equal("1234.50", span.GetAttribute("data-valor"));
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
    }
}
