using Microsoft.AspNetCore.Components;

namespace Andina.Ventas.Web.Components.Layout;

/// Las opciones del menú y a cuál pertenece cada dirección.
public static class MenuVentas
{
    public sealed record Opcion(string Clave, string Texto, string Ruta);

    public static readonly IReadOnlyList<Opcion> Opciones =
    [
        new("inicio", "Inicio", ""),
        new("clientes", "Clientes", "clientes"),
        new("productos", "Productos", "productos"),
        new("pedidos", "Pedidos", "pedidos"),
        new("facturas", "Facturas", "facturas"),
    ];

    /// Nula si la dirección no es de ninguna opción.
    public static Opcion? Actual(NavigationManager navegacion)
    {
        var seccion = navegacion.ToBaseRelativePath(navegacion.Uri).Split('/', '?', '#')[0];
        return Opciones.FirstOrDefault(o => o.Ruta.Equals(seccion, StringComparison.OrdinalIgnoreCase));
    }
}
