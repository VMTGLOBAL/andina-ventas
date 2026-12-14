using Andina.Ventas.Web.Components.Pantallas;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasLista : ContextoPantalla
{
    public static TheoryData<Type> Pantallas =>
    [
        typeof(Inicio), typeof(ListaClientes), typeof(ListaProductos),
        typeof(ListaPedidos), typeof(NuevoPedido), typeof(DetallePedido), typeof(ListaFacturas), typeof(DetalleFactura),
    ];

    [Theory]
    [MemberData(nameof(Pantallas))]
    public void CAP13_LaMarcaListaSoloApareceConElCircuitoInteractivo(Type pantalla)
    {
        Circuito(interactivo: false);
        var estatica = Render(Fragmento(pantalla));
        Assert.Empty(estatica.FindAll("[data-prueba='lista']"));

        Circuito(interactivo: true);
        var interactiva = Render(Fragmento(pantalla));
        Assert.True(interactiva.Find("[data-prueba='lista']").HasAttribute("hidden"));
    }

    static RenderFragment Fragmento(Type pantalla) => b =>
    {
        b.OpenComponent(0, pantalla);
        if (pantalla.GetProperty("Numero") is not null) b.AddAttribute(1, "Numero", "PED-00004");
        b.CloseComponent();
    };
}
