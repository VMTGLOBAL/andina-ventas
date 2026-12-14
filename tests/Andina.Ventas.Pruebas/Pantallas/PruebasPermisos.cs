using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasPermisos : ContextoPantalla
{
    public PruebasPermisos() => Api.DetallesPedido.Add(new PedidoDetalleApi(
        "PED-00004", "3", "Ferretería & Pinturas", Hoy, "Pendiente", 34.50m,
        [new("ACE-001", "Aceite", "und", 3m, 11.50m, 0m, 34.50m)], 30.00m, 4.50m, true, 34.50m, 1));

    [Theory]
    [InlineData("", false, false)]
    [InlineData("entregar", true, false)]
    [InlineData("facturar", false, true)]
    [InlineData("entregar,facturar", true, true)]
    public void CA14_ElDetalleDelPedidoSoloMuestraLosBotonesPermitidos(string acciones, bool entregar, bool facturar)
    {
        Usuario(FrontEnMemoria.Vendedor with { Acciones = acciones.Split(',', StringSplitOptions.RemoveEmptyEntries) });

        var cut = Render<DetallePedido>(p => p.Add(d => d.Numero, "PED-00004"));

        Assert.Equal(entregar, cut.FindAll("[data-prueba='entregar']").Count == 1);
        Assert.Equal(facturar, cut.FindAll("[data-prueba='facturar']").Count == 1);
        Assert.NotEmpty(cut.FindAll("[data-prueba='imprimir']"));
    }
}
