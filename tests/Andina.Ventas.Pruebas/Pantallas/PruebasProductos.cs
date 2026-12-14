using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasProductos : ContextoPantalla
{
    [Fact]
    public void CAP04_CadaProductoMuestraPrecioFinalMinoristaYTarifaDeIva()
    {
        for (var i = 1; i <= 10; i++)
        {
            var codigo = $"PRO-{i:00}";
            var tarifa = i == 10 ? 0m : 0.15m;
            Api.Productos.Add(new ProductoApi(codigo, $"Producto {i}", tarifa));
            Api.Precios[(codigo, "minorista")] = new PrecioApi(100m * i, 15m * i, 115m * i);
        }

        var cut = Render<ListaProductos>();

        var filas = cut.FindAll("[data-prueba='tabla-productos'] tbody tr")
            .Select(tr => tr.QuerySelectorAll("td").Select(td => td.TextContent.Trim()).ToArray())
            .ToList();
        Assert.Equal(10, filas.Count);
        Assert.Equal(["PRO-01", "Producto 1", "$ 115,00", "15 %"], filas[0]);
        Assert.Equal(["PRO-10", "Producto 10", "$ 1.150,00", "0 %"], filas[9]);
        Assert.Equal(1, Api.Veces("GET /api/productos"));
        Assert.Equal(1, Api.Veces("GET /api/precios?producto=PRO-01&lista=minorista"));
    }

    [Fact]
    public void CAP04_UnProductoSinPrecioNoInventaCero()
    {
        Api.Productos.Add(new ProductoApi("SIN-01", "Sin precio", 0.15m));

        var cut = Render<ListaProductos>();

        Assert.Contains("Sin precio", cut.Find("tbody tr td:nth-child(3)").TextContent);
        Assert.Empty(cut.FindAll("[data-valor]"));
        Assert.Empty(cut.FindAll("[role='alert']"));
    }
}
