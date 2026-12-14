namespace Andina.Ventas.Web.Components.Layout;

/// Una opción del menú. La clave es la de «menu» en POST /api/sesion (specs/acceso.md).
public sealed record OpcionMenu(string Clave, string Texto, string Ruta)
{
    public static readonly IReadOnlyList<OpcionMenu> Todas =
    [
        new("inicio", "Inicio", ""),
        new("clientes", "Clientes", "clientes"),
        new("productos", "Productos", "productos"),
        new("pedidos", "Pedidos", "pedidos"),
        new("facturas", "Facturas", "facturas"),
    ];

    /// La opción de una ruta relativa: «pedidos/nuevo» es de Pedidos.
    public static OpcionMenu? DeRuta(string rutaRelativa)
    {
        var primera = rutaRelativa.Split('?', '#')[0].Split('/')[0];
        return Todas.FirstOrDefault(o => o.Ruta.Equals(primera, StringComparison.OrdinalIgnoreCase));
    }
}
