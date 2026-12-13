namespace Andina.Ventas.Dominio;

/// Precio va en los términos de la lista del cliente; Descuento es una fracción.
public sealed record LineaCalculo(decimal Cantidad, decimal Precio, decimal TarifaIva, decimal Descuento = 0m);

public sealed record Totales(decimal Subtotal, decimal Iva, decimal Total);

/// Precio unitario de un producto en una lista, tal como se muestra al consultarlo.
public sealed record PrecioConsultado(decimal SinIva, decimal Iva, decimal Final);

/// «Reglas de dinero» de specs/base-comun.md.
public static class CalculadoraIva
{
    // CA-05: neto de un importe que ya trae el IVA.
    public static decimal Neto(decimal importeConIva, decimal tarifa) =>
        Dinero.Redondear(importeConIva / (1 + tarifa));

    // El precio de una línea sin el IVA que pueda llevar dentro.
    public static decimal PrecioSinIva(decimal precio, decimal tarifa, bool incluyeIva) =>
        incluyeIva ? Neto(precio, tarifa) : Dinero.Redondear(precio);

    // Total de una línea: cantidad x precio x (1 - descuento), a 2 decimales.
    public static decimal TotalLinea(LineaCalculo linea) =>
        Dinero.Redondear(linea.Cantidad * linea.Precio * (1 - linea.Descuento));

    // CA-02: se redondea el total de cada línea y el IVA del documento, que sale de la suma.
    public static Totales Calcular(Cliente cliente, IEnumerable<LineaCalculo> lineas)
    {
        var conIva = cliente.Lista.IncluyeIva;
        var suma = 0.00m;
        var iva = 0.00m;
        foreach (var linea in lineas)
        {
            var total = TotalLinea(linea);
            suma += total;
            // CA-03: una línea de tarifa 0 no aporta IVA. Con IVA incluido, la base es el neto de la línea.
            iva += (conIva ? Neto(total, linea.TarifaIva) : total) * linea.TarifaIva;
        }

        // CA-04
        iva = cliente.Exento ? 0.00m : Dinero.Redondear(iva);

        // Con IVA incluido el total es la suma de las líneas; si no, el IVA se suma aparte (CA-06).
        return conIva ? new Totales(suma - iva, iva, suma) : new Totales(suma, iva, suma + iva);
    }

    // CA-05 y CA-06
    public static PrecioConsultado? Precio(Producto producto, ListaPrecios lista)
    {
        if (lista.Precio(producto) is not { } precio) return null;

        var sinIva = lista.IncluyeIva ? Neto(precio, producto.TarifaIva) : precio;
        var final = lista.IncluyeIva ? precio : Dinero.Redondear(precio * (1 + producto.TarifaIva));
        return new PrecioConsultado(sinIva, final - sinIva, final);
    }
}
