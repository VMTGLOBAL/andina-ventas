using Andina.Ventas.Web.Components.Pantallas;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasDetalle : PruebaPantalla
{
    NavigationManager Navegacion => Services.GetRequiredService<NavigationManager>();
    string Ruta => Navegacion.ToBaseRelativePath(Navegacion.Uri);

    IRenderedComponent<PedidoDetallePantalla> AbrirPedido() =>
        Render<PedidoDetallePantalla>(p => p.Add(d => d.Numero, "PED-00004"));

    static string[] Valores(IRenderedComponent<IComponent> vista) =>
        [.. new[] { "subtotal", "iva", "total" }.Select(id => vista.Find(P(id)).GetAttribute("data-valor")!)];

    [Theory]
    [InlineData("Pendiente", true)]
    [InlineData("Entregado", true)]
    [InlineData("Facturado", false)]
    public void CAP09_DetalleConMontosYFacturarSoloSiNoEstaFacturado(string estado, bool facturable)
    {
        Api.DetallesPedido.Add(Documentos.Pedido(estado));

        var vista = AbrirPedido();

        Assert.Equal("PED-00004", vista.Find(P("numero-pedido")).TextContent);
        Assert.Equal(estado, vista.Find(P("estado-pedido")).TextContent);
        Assert.Equal(["1248.39", "187.26", "1435.65"], Valores(vista));
        Assert.Equal(facturable ? 1 : 0, vista.FindAll(P("facturar")).Count);
    }

    [Fact]
    public void CAP10_FacturarLlamaAlApiYAbreLaFactura()
    {
        Api.DetallesPedido.Add(Documentos.Pedido());
        Api.DetallesFactura.Add(Documentos.Factura());

        AbrirPedido().Find(P("facturar")).Click();

        Assert.Contains("facturar PED-00004", Api.Llamadas);
        Assert.Equal("facturas/001-001-000000005", Ruta);

        var factura = Render<FacturaDetallePantalla>(p => p.Add(d => d.Numero, "001-001-000000005"));
        Assert.Equal("001-001-000000005", factura.Find(P("numero-factura")).TextContent);
        Assert.Equal("Facturado", factura.Find(P("estado-pedido")).TextContent);
        Assert.Equal(["1248.39", "187.26", "1435.65"], Valores(factura));
    }

    [Fact]
    public void CAP10_SiYaEstabaFacturadoMuestraElMensaje()
    {
        Api.DetallesPedido.Add(Documentos.Pedido());
        Api.RespuestaFacturar = new(null, "El pedido ya está facturado", Conflicto: true);
        var vista = AbrirPedido();

        vista.Find(P("facturar")).Click();

        Assert.Equal("El pedido ya está facturado", vista.Find(P("error")).TextContent);
        Assert.Equal("", Ruta);
    }

    [Fact]
    public void CAP18_EntregarPasaElPedidoAEntregado()
    {
        Api.DetallesPedido.Add(Documentos.Pedido());
        var vista = AbrirPedido();

        vista.Find(P("entregar")).Click();

        Assert.Contains("entregar PED-00004", Api.Llamadas);
        Assert.Equal("Entregado", vista.Find(P("estado-pedido")).TextContent);
        Assert.Empty(vista.FindAll(P("entregar")));
        Assert.Single(vista.FindAll(P("facturar")));
    }

    [Fact]
    public void CAP18_ConConflictoMuestraElMensajeDelApi()
    {
        Api.DetallesPedido.Add(Documentos.Pedido());
        Api.RespuestaEntregar = new(null, "El pedido ya está entregado", Conflicto: true);
        var vista = AbrirPedido();

        vista.Find(P("entregar")).Click();

        Assert.Equal("El pedido ya está entregado", vista.Find(P("error")).TextContent);
    }
}
