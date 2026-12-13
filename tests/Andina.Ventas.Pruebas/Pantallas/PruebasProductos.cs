using System.Net;
using System.Text;
using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasProductos : PruebaPantalla
{
    [Fact]
    public void CAP04_CadaProductoMuestraCodigoDescripcionPrecioMinoristaYTarifa()
    {
        for (var i = 1; i <= 10; i++)
        {
            var codigo = $"PRO-{i:000}";
            Api.Productos.Add(new(codigo, $"Producto {i}", i % 2 == 0 ? 0m : 0.15m));
            Api.Precios[(codigo, "minorista")] = new(i * 10m, 0m, i * 10m + 0.50m);
        }

        var vista = Render<Productos>();

        var filas = vista.FindAll($"{P("tabla-productos")} tbody tr");
        Assert.Equal(10, filas.Count);
        for (var i = 1; i <= 10; i++)
        {
            var celdas = filas[i - 1].Children;
            Assert.Equal($"PRO-{i:000}", celdas[0].TextContent.Trim());
            Assert.Equal($"Producto {i}", celdas[1].TextContent.Trim());
            Assert.Equal($"$ {i * 10},50", celdas[2].TextContent.Trim());
            Assert.Equal($"{i * 10}.50", celdas[2].QuerySelector("[data-valor]")!.GetAttribute("data-valor"));
            Assert.Equal(i % 2 == 0 ? "0 %" : "15 %", celdas[3].TextContent.Trim());
        }
    }

    [Fact]
    public async Task CAP04_ElAdaptadorPideProductosYPreciosPorLasRutasDelContrato()
    {
        var servidor = new Servidor(ruta => ruta switch
        {
            "/api/productos" => (HttpStatusCode.OK, """[{"codigo":"MON 24","descripcion":"Monitor","tarifaIva":0.15}]"""),
            "/api/precios?producto=MON%2024&lista=minorista" => (HttpStatusCode.OK, """{"sinIva":189.90,"iva":28.49,"final":218.39}"""),
            _ => (HttpStatusCode.NotFound, """{"error":"El producto no existe"}"""),
        });
        IApiVentas api = new ApiVentas(new HttpClient(servidor) { BaseAddress = new Uri("http://localhost:5280") });

        var producto = Assert.Single(await api.ProductosAsync());
        var precio = await api.PrecioAsync(producto.Codigo, "minorista");

        Assert.Equal(new Producto("MON 24", "Monitor", 0.15m), producto);
        Assert.Equal(218.39m, precio!.Final);
        Assert.Null(await api.PrecioAsync("NO-HAY", "minorista"));
    }

    sealed class Servidor(Func<string, (HttpStatusCode Estado, string Json)> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken ct)
        {
            var (estado, json) = responder(peticion.RequestUri!.PathAndQuery);
            return Task.FromResult(new HttpResponseMessage(estado)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }
}
