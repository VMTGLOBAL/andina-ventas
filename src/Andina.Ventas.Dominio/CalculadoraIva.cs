namespace Andina.Ventas.Dominio;

public sealed record LineaCalculo(decimal Cantidad, decimal PrecioSinIva, decimal TarifaIva);

public sealed record Totales(decimal Subtotal, decimal Iva, decimal Total);

/// Precio unitario de un producto en una lista, tal como se muestra al consultarlo.
public sealed record PrecioConsultado(decimal SinIva, decimal Iva, decimal Final);

public static class CalculadoraIva
{
    // CA-02 y CA-03: se redondea el total de cada línea y el IVA del documento, nada más.
    public static Totales Calcular(Cliente cliente, IEnumerable<LineaCalculo> lineas)
    {
        var subtotal = 0.00m;
        var iva = 0.00m;
        foreach (var linea in lineas)
        {
            var total = Dinero.Redondear(linea.Cantidad * linea.PrecioSinIva);
            subtotal += total;
            iva += total * linea.TarifaIva;
        }

        // CA-04
        iva = cliente.Exento ? 0.00m : Dinero.Redondear(iva);
        return new Totales(subtotal, iva, subtotal + iva);
    }

    // CA-05: el final sale del precio sin redondear, para que una lista con IVA muestre su precio exacto.
    public static PrecioConsultado? Precio(Producto producto, ListaPrecios lista)
    {
        if (lista.PrecioSinIva(producto) is not { } exacto) return null;

        var sinIva = Dinero.Redondear(exacto);
        var final = Dinero.Redondear(exacto * (1 + producto.TarifaIva));
        return new PrecioConsultado(sinIva, final - sinIva, final);
    }
}
