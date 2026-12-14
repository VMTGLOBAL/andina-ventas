using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasNuevoPedido : ContextoPantalla
{
    public PruebasNuevoPedido()
    {
        Api.Clientes.AddRange([
            new("1", "Comercial Norte", "Mayorista", 0m, false, false),
            new("4", "Fundación Ayuda", "Minorista", 0m, true, false),
            new("5", "La Ferre Express", "Minorista", 0m, false, true),
        ]);
        Api.Productos.AddRange([
            new("PAP-A4", "Papel A4", 0.15m),
            new("MOU-INAL", "Mouse inalámbrico", 0.15m),
        ]);
        // El doble pone precios distintos por cliente para ver que la pantalla muestra los del API.
        Api.Calculo = pedido =>
        {
            var precio = pedido.Cliente == "1" ? 9m : 10m;
            var lineas = pedido.Lineas
                .Select(l => new LineaApi(l.Producto, "x", "und", l.Cantidad, precio, 0m, precio * l.Cantidad))
                .ToList();
            var subtotal = lineas.Sum(l => l.Importe);
            return RespuestaApi<CalculoApi>.Ok(new CalculoApi(lineas, subtotal, subtotal * 0.15m, subtotal * 1.15m));
        };
    }

    static void Elegir(IRenderedComponent<NuevoPedido> cut, string dato, string valor) =>
        cut.Find($"[data-prueba='{dato}']").Change(valor);

    static void Agregar(IRenderedComponent<NuevoPedido> cut, string producto, string cantidad)
    {
        Elegir(cut, "producto", producto);
        cut.Find("[data-prueba='cantidad']").Input(cantidad);
        cut.Find("[data-prueba='agregar-linea']").Click();
    }

    static List<string[]> Lineas(IRenderedComponent<NuevoPedido> cut) =>
        cut.FindAll("[data-prueba='lineas'] tbody tr")
            .Select(tr => tr.QuerySelectorAll("td").Select(td => td.TextContent.Trim()).ToArray())
            .ToList();

    static string[] Totales(IRenderedComponent<NuevoPedido> cut) =>
        cut.FindAll(".totales dd").Select(dd => dd.TextContent.Trim()).ToArray();

    static string Error(IRenderedComponent<NuevoPedido> cut) => cut.Find("[data-prueba='error']").TextContent.Trim();

    [Fact]
    public void CAP06_ElClienteBloqueadoApareceDeshabilitadoYMarcado()
    {
        var cut = Render<NuevoPedido>();

        var opciones = cut.FindAll("[data-prueba='cliente'] option").ToDictionary(o => o.GetAttribute("value")!);
        Assert.True(opciones["5"].HasAttribute("disabled"));
        Assert.Equal("La Ferre Express · Bloqueado", opciones["5"].TextContent.Trim());
        Assert.False(opciones["1"].HasAttribute("disabled"));
        Assert.False(opciones["4"].HasAttribute("disabled"));
        Assert.Equal("Fundación Ayuda · Exento", opciones["4"].TextContent.Trim());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("")]
    public void CAP07_UnaCantidadQueNoEsMayorQueCeroNoSeAgrega(string cantidad)
    {
        var cut = Render<NuevoPedido>();
        Elegir(cut, "cliente", "1");

        Agregar(cut, "PAP-A4", cantidad);

        Assert.Empty(Lineas(cut));
        var campo = cut.Find("[data-prueba='cantidad']");
        Assert.Equal("true", campo.GetAttribute("aria-invalid"));
        Assert.Equal("La cantidad debe ser mayor que cero",
            cut.Find($"#{campo.GetAttribute("aria-describedby")}").TextContent.Trim());
        Assert.Empty(Api.Calculados);
    }

    [Fact]
    public void CAP08_GuardarLlamaAlApiYAbreElPedido()
    {
        Api.PedidoCreado = RespuestaApi<PedidoCreadoApi>.Ok(
            new PedidoCreadoApi("PED-00004", "Pendiente", 18m, 2.70m, 20.70m, []), 201);
        var cut = Render<NuevoPedido>();
        Elegir(cut, "cliente", "1");
        Agregar(cut, "PAP-A4", "2");
        Agregar(cut, "MOU-INAL", "1.5");

        cut.Find("[data-prueba='guardar-pedido']").Click();

        var enviado = Assert.Single(Api.Creados);
        Assert.Equal("1", enviado.Cliente);
        Assert.Equal([new("PAP-A4", 2m), new NuevaLineaApi("MOU-INAL", 1.5m)], enviado.Lineas);
        Assert.EndsWith("/pedidos/PED-00004", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void CAP08_Con422SeQuedaEnLaPantallaYMuestraElMensajeDelApi()
    {
        Api.PedidoCreado = RespuestaApi<PedidoCreadoApi>.Falla(422, "El cliente está bloqueado");
        var cut = Render<NuevoPedido>();
        var antes = Services.GetRequiredService<NavigationManager>().Uri;
        Elegir(cut, "cliente", "1");
        Agregar(cut, "PAP-A4", "2");

        cut.Find("[data-prueba='guardar-pedido']").Click();

        Assert.Equal("El cliente está bloqueado", Error(cut));
        Assert.Equal(antes, Services.GetRequiredService<NavigationManager>().Uri);
        Assert.Single(Lineas(cut));
        Assert.False(cut.Find("[data-prueba='guardar-pedido']").HasAttribute("disabled"));
    }

    [Fact]
    public void CAP17_AgregarQuitarYCambiarDeClienteMuestranLosMontosDelApi()
    {
        var cut = Render<NuevoPedido>();
        Assert.Contains("Aún no hay líneas. Elige un producto y agrégalo.", cut.Find("[data-prueba='lineas']").TextContent);
        Elegir(cut, "cliente", "1");

        Agregar(cut, "PAP-A4", "2");
        Assert.Equal(["PAP-A4", "2", "$ 9,00", "$ 18,00", "Quitar"], Lineas(cut)[0]);
        Assert.Equal(["$ 18,00", "$ 2,70", "$ 20,70"], Totales(cut));

        // Dos líneas iguales también valen.
        Agregar(cut, "PAP-A4", "2");
        Assert.Equal(2, Lineas(cut).Count);
        Assert.Equal(["$ 36,00", "$ 5,40", "$ 41,40"], Totales(cut));

        Elegir(cut, "cliente", "4");
        Assert.Equal(["PAP-A4", "2", "$ 10,00", "$ 20,00", "Quitar"], Lineas(cut)[0]);
        Assert.Equal(["$ 40,00", "$ 6,00", "$ 46,00"], Totales(cut));

        cut.FindAll("[data-prueba='lineas'] button")[0].Click();
        Assert.Single(Lineas(cut));
        Assert.Equal(["$ 20,00", "$ 3,00", "$ 23,00"], Totales(cut));

        cut.Find("[data-prueba='lineas'] button").Click();
        Assert.Empty(Lineas(cut));
        Assert.Equal(["—", "—", "—"], Totales(cut));
        Assert.Empty(Api.Creados);
    }

    [Fact]
    public void CAP17_SinClienteLasLineasNoTienenMontosHastaElegirlo()
    {
        var cut = Render<NuevoPedido>();

        Agregar(cut, "PAP-A4", "3");
        Assert.Equal(["PAP-A4", "3", "—", "—", "Quitar"], Lineas(cut)[0]);
        Assert.Empty(Api.Calculados);

        Elegir(cut, "cliente", "1");
        Assert.Equal(["PAP-A4", "3", "$ 9,00", "$ 27,00", "Quitar"], Lineas(cut)[0]);
    }

    [Fact]
    public void CAP17_SiElCalculoFallaNoQuedanMontosViejos()
    {
        var cut = Render<NuevoPedido>();
        Elegir(cut, "cliente", "1");
        Agregar(cut, "PAP-A4", "2");

        Api.Calculo = _ => RespuestaApi<CalculoApi>.Falla(422, "El producto no existe");
        Agregar(cut, "MOU-INAL", "1");

        Assert.Equal("El producto no existe", Error(cut));
        Assert.Equal(["—", "—", "—"], Totales(cut));
    }

    [Fact]
    public void CAP12_CadaControlTieneLabelYCadaBotonTieneTexto()
    {
        var cut = Render<NuevoPedido>();
        Elegir(cut, "cliente", "1");
        Agregar(cut, "PAP-A4", "2");

        Formularios.Revisar(cut.Nodes);
        Assert.Equal(["Producto", "Cantidad", "Cliente"], cut.FindAll("label").Select(l => l.TextContent.Trim()));
    }
}
