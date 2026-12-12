namespace Andina.Ventas.Dominio;

/// Precio guardado para una lista; IncluyeIva dice en qué términos está ese valor.
public sealed record PrecioProducto(int ListaId, decimal Valor, bool IncluyeIva);

/// TarifaIva es una fracción: 0.15 o 0.
public sealed record Producto(string Codigo, string Descripcion, decimal TarifaIva, IReadOnlyList<PrecioProducto> Precios);
