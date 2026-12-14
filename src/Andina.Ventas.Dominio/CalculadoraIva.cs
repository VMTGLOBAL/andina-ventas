namespace Andina.Ventas.Dominio;

/// Línea de un documento. Precio e Importe van en los términos de la lista (con IVA si lo incluye).
/// Descuento y TarifaIva son fracciones.
public sealed record LineaCalculo(decimal Cantidad, decimal Precio, decimal Descuento, decimal TarifaIva)
{
    // CA-18
    public decimal Importe => Dinero.Redondear(Cantidad * Precio * (1 - Descuento));

    /// Importe sin IVA; solo tiene sentido si la lista incluye el IVA.
    public decimal Neto => CalculadoraIva.Neto(Importe, TarifaIva);
}

/// SumaLineas es la suma de los importes; con IVA incluido no coincide con Subtotal.
public sealed record Totales(decimal SumaLineas, decimal Subtotal, decimal Iva, decimal Total);

/// Precio unitario de un producto en una lista, tal como se muestra al consultarlo.
public sealed record PrecioConsultado(decimal SinIva, decimal Iva, decimal Final);

public static class CalculadoraIva
{
    public static Totales Calcular(IEnumerable<LineaCalculo> lineas, bool listaIncluyeIva, bool clienteExento)
    {
        var todas = lineas.ToList();
        var suma = todas.Sum(l => l.Importe) + 0.00m;
        // CA-04
        var iva = clienteExento ? 0.00m : Iva(todas, listaIncluyeIva);
        var total = listaIncluyeIva ? suma : suma + iva;
        return new Totales(suma, total - iva, iva, total);
    }

    // CA-15 y CA-19: se redondea sobre la suma de la base de cada tarifa; la tarifa 0 no entra (CA-03).
    static decimal Iva(IReadOnlyList<LineaCalculo> lineas, bool listaIncluyeIva) => lineas
        .Where(l => l.TarifaIva > 0)
        .GroupBy(l => l.TarifaIva)
        .Sum(g => Dinero.Redondear(g.Sum(l => listaIncluyeIva ? l.Neto : l.Importe) * g.Key)) + 0.00m;

    // CA-05: es el importe × 100 / 115, a 2 decimales.
    internal static decimal Neto(decimal conIva, decimal tarifa) => Dinero.Redondear(conIva / (1 + tarifa));

    // CA-16
    public static PrecioConsultado? Precio(Producto producto, ListaPrecios lista)
    {
        if (lista.Precio(producto) is not { } precio) return null;

        if (lista.IncluyeIva)
        {
            var sinIva = Neto(precio, producto.TarifaIva);
            return new PrecioConsultado(sinIva, precio - sinIva, precio);
        }

        var iva = Dinero.Redondear(precio * producto.TarifaIva);
        return new PrecioConsultado(precio, iva, precio + iva);
    }
}
