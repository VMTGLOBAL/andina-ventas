using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasDetallePedido : ContextoPantalla
{
    void ConPedido(string estado) => Api.DetallesPedido.Add(new PedidoDetalleApi(
        "PED-00004", "3", "Ferretería & Pinturas", Hoy, estado, 34.50m,
        [new("ACE-001", "Aceite", "und", 3m, 11.50m, 0m, 34.50m)], 30.00m, 4.50m, true, 34.50m, 1));

    IRenderedComponent<DetallePedido> Abrir() => Render<DetallePedido>(p => p.Add(d => d.Numero, "PED-00004"));

    static string Dato(IRenderedComponent<DetallePedido> cut, string dato) =>
        cut.Find($"[data-prueba='{dato}']").TextContent.Trim();

    static bool Hay(IRenderedComponent<DetallePedido> cut, string dato) => cut.FindAll($"[data-prueba='{dato}']").Count > 0;

    string Direccion => Services.GetRequiredService<NavigationManager>().Uri;

    [Theory]
    [InlineData("Pendiente")]
    [InlineData("Entregado")]
    public void CAP09_PendienteOEntregadoMuestraLosTotalesYElBotonFacturar(string estado)
    {
        ConPedido(estado);

        var cut = Abrir();

        Assert.Equal("PED-00004", Dato(cut, "numero-pedido"));
        Assert.Equal(estado, Dato(cut, "estado-pedido"));
        Assert.Equal(["30.00", "4.50", "34.50"], new[] { "subtotal", "iva", "total" }
            .Select(id => cut.Find($"[data-prueba='{id}']").GetAttribute("data-valor")!));
        Assert.Equal("$ 34,50", Dato(cut, "total"));
        Assert.Equal("Facturar", Dato(cut, "facturar"));
        Assert.Equal("/pedidos/PED-00004/imprimir", cut.Find("[data-prueba='imprimir']").GetAttribute("href"));
        Assert.Contains("Ferretería & Pinturas", cut.Markup.Replace("&amp;", "&"));
        Assert.Contains("14/12/2026", cut.Markup);
        Assert.Contains("IVA incluido", cut.Find(".datos").TextContent);
    }

    [Theory]
    [InlineData("2026-12-15", "15/12/2026")]
    [InlineData(null, "—")]
    public void CAP19_MuestraLaFechaDeEntregaEntreFechaYPrecios(string? entrega, string texto)
    {
        ConPedido("Pendiente");
        Api.DetallesPedido[0] = Api.DetallesPedido[0] with
        {
            FechaEntrega = entrega is null ? null : DateOnly.Parse(entrega, System.Globalization.CultureInfo.InvariantCulture),
        };

        var cut = Abrir();

        Assert.Equal(["Cliente", "Fecha", "Entrega", "Precios"], cut.FindAll(".datos dt").Select(d => d.TextContent));
        Assert.Equal(texto, cut.FindAll(".datos dd")[2].TextContent.Trim());
    }

    [Fact]
    public void CAP09_FacturadoNoMuestraElBotonFacturar()
    {
        ConPedido("Facturado");

        var cut = Abrir();

        Assert.False(Hay(cut, "facturar"));
        Assert.False(Hay(cut, "entregar"));
        Assert.True(Hay(cut, "total"));
        Assert.True(Hay(cut, "imprimir"));
    }

    [Fact]
    public void CAP09_UnPedidoQueNoExisteMuestraElMensajeDelApi()
    {
        var cut = Abrir();

        Assert.Equal("No existe", Dato(cut, "error"));
        Assert.False(Hay(cut, "facturar"));
    }

    [Fact]
    public void CAP10_FacturarLlamaAlApiYAbreLaFactura()
    {
        ConPedido("Pendiente");
        Api.FacturaCreada = RespuestaApi<FacturaCreadaApi>.Ok(
            new FacturaCreadaApi("001-001-000000005", "PED-00004", 30m, 4.50m, 34.50m, "Facturado"), 201);
        var cut = Abrir();

        cut.Find("[data-prueba='facturar']").Click();

        Assert.Equal(1, Api.Veces("POST /api/pedidos/PED-00004/factura"));
        Assert.EndsWith("/facturas/001-001-000000005", Direccion);
    }

    [Fact]
    public void CAP10_Con409MuestraQueElPedidoYaEstaFacturado()
    {
        ConPedido("Pendiente");
        Api.FacturaCreada = RespuestaApi<FacturaCreadaApi>.Falla(409, "El pedido ya está facturado");
        var cut = Abrir();
        var antes = Direccion;

        cut.Find("[data-prueba='facturar']").Click();

        Assert.Equal("El pedido ya está facturado", Dato(cut, "error"));
        Assert.Equal(antes, Direccion);
    }

    [Fact]
    public void CAP18_EntregarPasaElPedidoAEntregado()
    {
        ConPedido("Pendiente");
        Api.Entrega = RespuestaApi<EntregaApi>.Ok(new EntregaApi("NE-000003", "PED-00004", "Entregado"), 201);
        var cut = Abrir();
        Assert.Equal("Entregar", Dato(cut, "entregar"));

        cut.Find("[data-prueba='entregar']").Click();

        Assert.Equal(1, Api.Veces("POST /api/pedidos/PED-00004/entrega"));
        Assert.Equal("Entregado", Dato(cut, "estado-pedido"));
        Assert.False(Hay(cut, "entregar"));
        Assert.True(Hay(cut, "facturar"));
    }

    [Fact]
    public void CAP18_Con409MuestraElMensajeDelApi()
    {
        ConPedido("Pendiente");
        Api.Entrega = RespuestaApi<EntregaApi>.Falla(409, "El pedido ya está entregado");
        var cut = Abrir();

        cut.Find("[data-prueba='entregar']").Click();

        Assert.Equal("El pedido ya está entregado", Dato(cut, "error"));
    }

    [Fact]
    public void CAP12_LosBotonesDelDetalleTienenTexto()
    {
        ConPedido("Pendiente");

        Formularios.Revisar(Abrir().Nodes);
    }
}
