using Andina.Ventas.Web.Components.Pantallas;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasFormularios : PruebaPantalla
{
    public PruebasFormularios()
    {
        Api.Clientes.Add(new("1", "María José Ñaupari", "Minorista", 0m, false, false));
        Api.Productos.Add(new("ACE-001", "Aceite", 0.15m));
        Api.DetallesPedido.Add(Documentos.Pedido());
        Api.DetallesFactura.Add(Documentos.Factura());
    }

    static void RevisarControles(IRenderedComponent<IComponent> vista)
    {
        foreach (var control in vista.FindAll("input, select, textarea"))
        {
            var id = control.GetAttribute("id");
            Assert.False(string.IsNullOrEmpty(id), $"Control sin id: {control.OuterHtml}");
            Assert.False(string.IsNullOrWhiteSpace(vista.Find($"label[for='{id}']").TextContent));
        }

        Assert.All(vista.FindAll("button"), b => Assert.False(string.IsNullOrWhiteSpace(b.TextContent)));
    }

    [Fact]
    public void CAP12_CadaControlTieneLabelYCadaBotonTexto()
    {
        var nuevo = Render<NuevoPedido>();
        nuevo.Find(P("producto")).Change("ACE-001");
        nuevo.Find(P("cantidad")).Input("2");
        nuevo.Find(P("agregar-linea")).Click();
        Assert.Equal(3, nuevo.FindAll("input, select").Count);
        Assert.Equal(3, nuevo.FindAll("button").Count); // agregar, quitar y guardar
        RevisarControles(nuevo);

        RevisarControles(Render<Clientes>());
        RevisarControles(Render<PedidoDetallePantalla>(p => p.Add(d => d.Numero, "PED-00004")));
        RevisarControles(Render<FacturaDetallePantalla>(p => p.Add(d => d.Numero, "001-001-000000005")));
        RevisarControles(Render<FacturaImprimir>(p => p.Add(d => d.Numero, "001-001-000000005")));
    }

    // Con prerender, un botón pintado antes del circuito perdería el clic (la paridad pulsa apenas lo ve).
    [Fact]
    public void CAP13_ElDetalleNoOfreceAccionesAntesDeSerInteractivo()
    {
        Interactivo(false);

        Assert.Empty(Render<PedidoDetallePantalla>(p => p.Add(d => d.Numero, "PED-00004"))
            .FindAll($"button, {P("facturar")}, {P("imprimir")}"));
        Assert.Empty(Render<FacturaDetallePantalla>(p => p.Add(d => d.Numero, "001-001-000000005"))
            .FindAll($"{P("numero-factura")}, {P("imprimir")}"));
        Assert.Empty(Api.Llamadas);
    }

    [Theory]
    [InlineData(typeof(Andina.Ventas.Web.Components.Pantallas.Pedidos), null)]
    [InlineData(typeof(NuevoPedido), null)]
    [InlineData(typeof(Andina.Ventas.Web.Components.Pantallas.Facturas), null)]
    [InlineData(typeof(PedidoDetallePantalla), "PED-00004")]
    [InlineData(typeof(FacturaDetallePantalla), "001-001-000000005")]
    public void CAP13_LasPantallasNuevasTambienMarcanLista(Type pantalla, string? numero)
    {
        RenderFragment fragmento = b =>
        {
            b.OpenComponent(0, pantalla);
            if (numero is not null) b.AddComponentParameter(1, "Numero", numero);
            b.CloseComponent();
        };

        Interactivo(false);
        Assert.Empty(Render(fragmento).FindAll(P("lista")));

        Interactivo(true);
        Assert.Single(Render(fragmento).FindAll(P("lista")));
    }
}
