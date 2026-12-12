namespace Andina.Ventas.Dominio;

public sealed record ListaPrecios(int Id, string Nombre, bool IncluyeIva, decimal Factor)
{
    /// Precio unitario sin IVA y sin redondear; null si el producto no tiene precio.
    public decimal? PrecioSinIva(Producto producto)
    {
        var propio = producto.Precios.FirstOrDefault(p => p.ListaId == Id);
        if (propio is not null) return SinIva(propio, producto.TarifaIva);

        // Sin precio propio se parte del de la lista base (la de menor id que tenga precio).
        var deBase = producto.Precios.OrderBy(p => p.ListaId).FirstOrDefault();
        // CA-06: el factor se aplica sobre el precio sin IVA.
        return deBase is null ? null : SinIva(deBase, producto.TarifaIva) * Factor;
    }

    // CA-05
    static decimal SinIva(PrecioProducto precio, decimal tarifa) =>
        precio.IncluyeIva ? precio.Valor / (1 + tarifa) : precio.Valor;
}
