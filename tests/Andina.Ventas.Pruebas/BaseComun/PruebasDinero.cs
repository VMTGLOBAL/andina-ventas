using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.BaseComun;

/// Reglas de dinero de specs/base-comun.md.
public class PruebasDinero
{
    static readonly ListaPrecios Minorista = new(1, "Minorista", IncluyeIva: true, Factor: 1m);
    static readonly ListaPrecios Mayorista = new(2, "Mayorista", IncluyeIva: false, Factor: 0.9m);

    // Precios base de 0_prices (lista Minorista, con IVA).
    static Producto Producto(string codigo, decimal precioBase, decimal tarifa = 0.15m) =>
        new(codigo, codigo, "und", tarifa, [new PrecioProducto(1, precioBase)]);

    static readonly Producto Mon24 = Producto("MON-24", 218.39m);
    static readonly Producto Lap14 = Producto("LAP-14", 977.50m);
    static readonly Producto CabHdmi = Producto("CAB-HDMI", 7.82m);
    static readonly Producto LibCont = Producto("LIB-CONT", 18.00m, tarifa: 0m);
    static readonly Producto PapA4 = Producto("PAP-A4", 5.46m);
    static readonly Producto MouInal = Producto("MOU-INAL", 14.94m);
    static readonly Producto Ton85A = Producto("TON-85A", 45.89m);
    static readonly Producto TecUsb = Producto("TEC-USB", 16.68m);

    static LineaCalculo Linea(ListaPrecios lista, Producto producto, decimal cantidad, decimal descuento = 0m) =>
        new(cantidad, lista.Precio(producto)!.Value, descuento, producto.TarifaIva);

    static Totales Calcular(ListaPrecios lista, params LineaCalculo[] lineas) =>
        CalculadoraIva.Calcular(lineas, lista.IncluyeIva, clienteExento: false);

    static void Montos(decimal subtotal, decimal iva, decimal total, Totales totales) =>
        Assert.Equal((subtotal, iva, total), (totales.Subtotal, totales.Iva, totales.Total));

    [Fact]
    public void CA02_ListaSinIva_TresUnidadesDeDiez_Iva450YTotal3450()
    {
        var totales = Calcular(Mayorista, new LineaCalculo(3, 10.00m, 0m, 0.15m));

        Montos(30.00m, 4.50m, 34.50m, totales);
    }

    [Fact]
    public void CA02_Redondeo_AlTotalDeCadaLineaYAlIvaDelDocumento()
    {
        // Líneas de 1,005 cada una: se redondean a 1,01 (lejos de cero) y el IVA sale de la suma.
        var totales = Calcular(Mayorista,
            new LineaCalculo(1, 1.005m, 0m, 0.15m), new LineaCalculo(1, 1.005m, 0m, 0.15m));

        Montos(2.02m, 0.30m, 2.32m, totales);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CA03_TarifaCero_NoGeneraIva(bool incluyeIva)
    {
        var totales = CalculadoraIva.Calcular([new LineaCalculo(3, 10.00m, 0m, 0m)], incluyeIva, clienteExento: false);

        Montos(30.00m, 0.00m, 30.00m, totales);
    }

    [Fact]
    public void CA04_ClienteExentoMinorista_PagaElPrecioDeSuListaSinIvaAparte()
    {
        var linea = Linea(Minorista, Mon24, 1);

        var totales = CalculadoraIva.Calcular([linea], Minorista.IncluyeIva, clienteExento: true);

        Assert.Equal(218.39m, linea.Precio);
        Montos(218.39m, 0.00m, 218.39m, totales);
    }

    [Fact]
    public void CA05_ListaMinorista_ElPrecioTraeElIvaYElNetoSeSacaDeLaLinea()
    {
        var linea = Linea(Minorista, Mon24, 1);

        Assert.Equal(218.39m, Minorista.Precio(Mon24));
        Assert.Equal(218.39m, linea.Importe);
        Assert.Equal(189.90m, linea.Neto);
    }

    [Fact]
    public void CA06_ListaMayorista_AplicaElFactorSobreElPrecioConIva()
    {
        Assert.Equal(879.75m, Mayorista.Precio(Lap14));
        Assert.Equal(196.55m, Mayorista.Precio(Mon24));
    }

    [Fact]
    public void CA14_DOR01_ListaConIvaIncluido()
    {
        var totales = Calcular(Minorista,
            Linea(Minorista, LibCont, 2), Linea(Minorista, PapA4, 3), Linea(Minorista, MouInal, 1));

        Montos(63.24m, 4.08m, 67.32m, totales);
        Assert.Equal(67.32m, totales.SumaLineas);
    }

    [Fact]
    public void CA15_DOR04_ElIvaSeRedondeaSobreLaSuma()
    {
        var totales = Calcular(Mayorista,
            Linea(Mayorista, Lap14, 2), Linea(Mayorista, Mon24, 2), Linea(Mayorista, CabHdmi, 4));

        Montos(2180.76m, 327.11m, 2507.87m, totales);
        Assert.Equal(2180.76m, totales.SumaLineas);
    }

    [Fact]
    public void CA17_DOR02_LineasConDescuento()
    {
        var totales = Calcular(Mayorista,
            Linea(Mayorista, Ton85A, 20, 0.05m), Linea(Mayorista, PapA4, 60, 0.05m),
            Linea(Mayorista, TecUsb, 15, 0.05m));

        Montos(1278.46m, 191.77m, 1470.23m, totales);
    }

    [Fact]
    public void CA18_ElMedioCentavoDeLaLineaSube() =>
        Assert.Equal(5.13m, new LineaCalculo(1, 10.25m, 0.5m, 0.15m).Importe);

    [Fact]
    public void CA19_ConIvaIncluido_CadaNetoSeRedondeaAntesDeSumar()
    {
        var lineas = Enumerable.Repeat(new LineaCalculo(1, 0.10m, 0m, 0.15m), 10).ToArray();

        var totales = Calcular(Minorista, lineas);

        Assert.All(lineas, l => Assert.Equal(0.09m, l.Neto));
        Montos(0.86m, 0.14m, 1.00m, totales);
    }

    [Fact]
    public void CA20_PrecioPropioDeLaLista_NoAplicaElFactor()
    {
        var producto = new Producto("P-1", "x", "und", 0.15m,
            [new PrecioProducto(1, 100.00m), new PrecioProducto(2, 80.00m)]);

        Assert.Equal(80.00m, Mayorista.Precio(producto));
    }

    [Fact]
    public void CA20_SinPrecioPropioNiBase_NoHayPrecio()
    {
        var producto = new Producto("P-1", "x", "und", 0.15m, [new PrecioProducto(2, 80.00m)]);

        Assert.Null(Minorista.Precio(producto));
    }
}
