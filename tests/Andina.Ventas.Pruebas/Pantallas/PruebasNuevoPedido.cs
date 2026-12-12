using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasNuevoPedido : PruebaPantalla
{
    public PruebasNuevoPedido()
    {
        Api.Clientes.AddRange(
        [
            new("1", "María José Ñaupari", "Minorista", 0m, false, false),
            new("4", "Fundación Manos Unidas", "Minorista", 0m, true, false),
            new("5", "Comercial La Economía", "Mayorista", 0.05m, false, true),
        ]);
        Api.Productos.AddRange([new("ACE-001", "Aceite", 0.15m), new("MON-24", "Monitor", 0.15m)]);
    }

    static void Agregar(IRenderedComponent<NuevoPedido> vista, string producto, string cantidad)
    {
        vista.Find(P("producto")).Change(producto);
        vista.Find(P("cantidad")).Input(cantidad);
        vista.Find(P("agregar-linea")).Click();
    }

    static List<string[]> Lineas(IRenderedComponent<NuevoPedido> vista) =>
        [.. vista.FindAll($"{P("lineas")} tbody tr")
            .Select(f => f.Children.Take(4).Select(c => c.TextContent.Trim()).ToArray())];

    static string[] Totales(IRenderedComponent<NuevoPedido> vista) =>
        [.. vista.FindAll(".totales dd").Select(d => d.TextContent.Trim())];

    string Ruta => Services.GetRequiredService<NavigationManager>().ToBaseRelativePath(
        Services.GetRequiredService<NavigationManager>().Uri);

    [Fact]
    public void CAP06_ElClienteBloqueadoApareceDeshabilitadoYMarcado()
    {
        var vista = Render<NuevoPedido>();

        var opciones = vista.FindAll($"{P("cliente")} option").Where(o => o.GetAttribute("value") != "").ToList();
        Assert.Equal(["1", "4", "5"], opciones.Select(o => o.GetAttribute("value")));
        Assert.Equal([false, false, true], opciones.Select(o => o.HasAttribute("disabled")));
        Assert.Equal("Comercial La Economía · Bloqueado", opciones[2].TextContent.Trim());
        Assert.Equal("Fundación Manos Unidas · Exento", opciones[1].TextContent.Trim());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("")]
    public void CAP07_UnaCantidadQueNoEsMayorQueCeroNoSeAgrega(string cantidad)
    {
        var vista = Render<NuevoPedido>();
        vista.Find(P("cliente")).Change("1");

        Agregar(vista, "ACE-001", cantidad);

        Assert.Empty(Lineas(vista));
        Assert.Equal("La cantidad debe ser mayor que cero", vista.Find("#cantidad-error").TextContent);
        Assert.Equal("cantidad-error", vista.Find(P("cantidad")).GetAttribute("aria-describedby"));
        Assert.Empty(Api.Calculados);
    }

    [Fact]
    public void CAP08_GuardarCreaElPedidoYAbreSuDetalle()
    {
        var vista = Render<NuevoPedido>();
        vista.Find(P("cliente")).Change("1");
        Agregar(vista, "ACE-001", "3");
        Agregar(vista, "MON-24", "1.5");

        vista.Find(P("guardar-pedido")).Click();

        var enviado = Assert.Single(Api.Creados);
        Assert.Equal("1", enviado.Cliente);
        Assert.Equal([new LineaPedida("ACE-001", 3m), new LineaPedida("MON-24", 1.5m)], enviado.Lineas);
        Assert.Equal("pedidos/PED-00004", Ruta);
    }

    [Fact]
    public void CAP08_ConErrorDeNegocioSeQuedaYMuestraElMensajeDelApi()
    {
        Api.RespuestaCrear = new(null, "El cliente está bloqueado");
        var vista = Render<NuevoPedido>();
        vista.Find(P("cliente")).Change("1");
        Agregar(vista, "ACE-001", "3");

        vista.Find(P("guardar-pedido")).Click();

        Assert.Equal("El cliente está bloqueado", vista.Find(P("error")).TextContent);
        Assert.Equal("", Ruta);
        Assert.Single(Lineas(vista));
        Assert.False(vista.Find(P("guardar-pedido")).HasAttribute("disabled"));
    }

    [Fact]
    public void CAP17_PrecioImporteYTotalesLosCalculaElApiSinGuardar()
    {
        var vista = Render<NuevoPedido>();
        vista.Find(P("cliente")).Change("1");

        Agregar(vista, "ACE-001", "3");
        Assert.Equal(["ACE-001", "3", "$ 10,00", "$ 30,00"], Assert.Single(Lineas(vista)));
        Assert.Equal(["$ 30,00", "$ 4,50", "$ 34,50"], Totales(vista));

        Agregar(vista, "MON-24", "1");
        Assert.Equal(["$ 40,00", "$ 6,00", "$ 46,00"], Totales(vista));

        vista.FindAll($"{P("lineas")} tbody button")[0].Click();
        Assert.Equal("MON-24", Assert.Single(Lineas(vista))[0]);
        Assert.Equal(["$ 10,00", "$ 1,50", "$ 11,50"], Totales(vista));

        vista.Find(P("cliente")).Change("4");
        Assert.Equal("4", Api.Calculados[^1].Cliente);
        Assert.Equal(4, Api.Calculados.Count);
        Assert.Empty(Api.Creados);
    }

    [Fact]
    public void CAP17_SinLineasNoHayMontos()
    {
        var vista = Render<NuevoPedido>();
        vista.Find(P("cliente")).Change("1");
        Agregar(vista, "ACE-001", "3");

        vista.FindAll($"{P("lineas")} tbody button")[0].Click();

        Assert.Equal(["—", "—", "—"], Totales(vista));
        Assert.Contains("Aún no hay líneas. Elige un producto y agrégalo.", vista.Markup);
        Assert.Single(Api.Calculados);
    }
}
