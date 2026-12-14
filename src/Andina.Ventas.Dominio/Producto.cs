namespace Andina.Ventas.Dominio;

/// Precio guardado para una lista, tal como está en el legado.
public sealed record PrecioProducto(int ListaId, decimal Valor);

/// Unidad es la de venta (und, resma, hr). TarifaIva es una fracción: 0.15 o 0.
/// DeInventario es falso solo en los servicios (mb_flag D).
public sealed record Producto(string Codigo, string Descripcion, string Unidad, decimal TarifaIva,
    IReadOnlyList<PrecioProducto> Precios, bool DeInventario = true);
