namespace Andina.Ventas.Dominio;

public sealed record ListaPrecios(int Id, string Nombre, bool IncluyeIva, decimal Factor)
{
    /// La lista base del legado (Minorista): de su precio se derivan los de las demás.
    public const int IdBase = 1;

    /// Precio unitario en los términos de la lista, a 2 decimales y sin quitarle el IVA;
    /// null si el producto no tiene precio propio ni base.
    public decimal? Precio(Producto producto)
    {
        // CA-20: el precio propio de la lista gana y no lleva factor.
        if (Guardado(producto, Id) is { } propio) return Dinero.Redondear(propio);

        // CA-06: el factor se aplica sobre el precio base, que ya trae el IVA.
        return Guardado(producto, IdBase) is { } deBase ? Dinero.Redondear(deBase * Factor) : null;
    }

    static decimal? Guardado(Producto producto, int listaId) =>
        producto.Precios.FirstOrDefault(p => p.ListaId == listaId)?.Valor;
}
