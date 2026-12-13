namespace Andina.Ventas.Dominio;

public sealed record ListaPrecios(int Id, string Nombre, bool IncluyeIva, decimal Factor)
{
    /// Precio unitario en los términos de la lista (con o sin IVA según IncluyeIva); null si no tiene precio.
    public decimal? Precio(Producto producto)
    {
        var propio = producto.Precios.FirstOrDefault(p => p.ListaId == Id);
        if (propio is not null) return Dinero.Redondear(propio.Valor);

        // Sin precio propio se parte del de la lista base (la de menor id que tenga precio).
        var deBase = producto.Precios.OrderBy(p => p.ListaId).FirstOrDefault();
        // CA-05 y CA-06: factor sobre el precio base tal como está guardado, sin quitarle el IVA.
        return deBase is null ? null : Dinero.Redondear(deBase.Valor * Factor);
    }
}
