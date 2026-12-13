using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.BaseComun;

public class PruebasDominio
{
    static readonly ListaPrecios Minorista = new(1, "Minorista", IncluyeIva: true, Factor: 1m);
    static readonly ListaPrecios Mayorista = new(2, "Mayorista", IncluyeIva: false, Factor: 0.9m);

    // Como en el legado: solo hay precio guardado en la lista base (Minorista), que ya trae el IVA.
    static Producto Producto(decimal precioBase, decimal tarifa = 0.15m) =>
        new("P-1", "Producto de prueba", tarifa, [new PrecioProducto(1, precioBase, IncluyeIva: true)]);

    static Cliente Cliente(ListaPrecios lista, bool exento = false, bool bloqueado = false) =>
        new("1", "Cliente de prueba", lista, Descuento: 0m, exento, bloqueado);

    [Fact]
    public void CA02_ListaSinIvaIncluido_TresUnidadesDeDiez_Subtotal30Iva450Total3450()
    {
        var totales = CalculadoraIva.Calcular(Cliente(Mayorista), [new LineaCalculo(3, 10.00m, 0.15m)]);

        Assert.Equal(new Totales(30.00m, 4.50m, 34.50m), totales);
    }

    [Fact]
    public void CA02_Redondeo_AlTotalDeCadaLineaYAlIvaDelDocumento()
    {
        // Líneas de 1,005 cada una: se redondean a 1,01 (lejos de cero) y el IVA sale de la suma.
        var totales = CalculadoraIva.Calcular(Cliente(Mayorista),
            [new LineaCalculo(1, 1.005m, 0.15m), new LineaCalculo(1, 1.005m, 0.15m)]);

        Assert.Equal(new Totales(2.02m, 0.30m, 2.32m), totales);
    }

    [Fact]
    public void CA02_ElDescuentoEntraEnElTotalDeLaLinea()
    {
        // 3 x 10,00 con 5 % de descuento: 28,50; IVA 4,275 -> 4,28.
        var totales = CalculadoraIva.Calcular(Cliente(Mayorista), [new LineaCalculo(3, 10.00m, 0.15m, 0.05m)]);

        Assert.Equal(new Totales(28.50m, 4.28m, 32.78m), totales);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CA03_TarifaCero_NoGeneraIva(bool listaConIva)
    {
        var lista = listaConIva ? Minorista : Mayorista;

        var totales = CalculadoraIva.Calcular(Cliente(lista), [new LineaCalculo(3, 10.00m, 0m)]);

        Assert.Equal(new Totales(30.00m, 0.00m, 30.00m), totales);
    }

    [Fact]
    public void CA04_ClienteExentoMinorista_PagaElPrecioDeSuListaConIvaCero()
    {
        var mon24 = Producto(218.39m);
        var precio = Minorista.Precio(mon24);

        var totales = CalculadoraIva.Calcular(Cliente(Minorista, exento: true),
            [new LineaCalculo(1, precio!.Value, mon24.TarifaIva)]);

        Assert.Equal(218.39m, precio);
        Assert.Equal(new Totales(218.39m, 0.00m, 218.39m), totales);
    }

    [Fact]
    public void CA05_ListaMinorista_ElPrecioLlevaElIvaYElNetoEs18990()
    {
        var mon24 = Producto(218.39m);

        Assert.Equal(218.39m, Minorista.Precio(mon24));
        Assert.Equal(189.90m, CalculadoraIva.Neto(218.39m, mon24.TarifaIva));
    }

    [Theory]
    [InlineData(977.50, 879.75)] // LAP-14
    [InlineData(218.39, 196.55)] // MON-24
    public void CA06_ListaMayorista_AplicaElFactorSobreElPrecioBaseConIva(double precioBase, double esperado)
    {
        Assert.Equal((decimal)esperado, Mayorista.Precio(Producto((decimal)precioBase)));
    }

    [Fact]
    public void CA06_ListaMayorista_ElIvaSeSumaAparte()
    {
        var mon24 = Producto(218.39m);

        var totales = CalculadoraIva.Calcular(Cliente(Mayorista),
            [new LineaCalculo(1, Mayorista.Precio(mon24)!.Value, mon24.TarifaIva)]);

        Assert.Equal(new Totales(196.55m, 29.48m, 226.03m), totales);
    }

    [Fact]
    public void CA06_PrecioPropioDeLaLista_NoVuelveAAplicarElFactor()
    {
        var producto = new Producto("P-1", "x", 0.15m,
            [new PrecioProducto(1, 11.50m, true), new PrecioProducto(2, 8.00m, false)]);

        Assert.Equal(8.00m, Mayorista.Precio(producto));
    }

    [Fact]
    public void CA14_Dor01_ConIvaIncluido_ElIvaSaleDeLaSumaDeNetos()
    {
        var totales = CalculadoraIva.Calcular(Cliente(Minorista),
        [
            new LineaCalculo(2, 18.00m, 0m),    // LIB-CONT
            new LineaCalculo(3, 5.46m, 0.15m),  // PAP-A4: neto 14,24
            new LineaCalculo(1, 14.94m, 0.15m), // MOU-INAL: neto 12,99
        ]);

        // Netos 27,23 x 15 % = 4,08; por línea daría 4,09.
        Assert.Equal(new Totales(63.24m, 4.08m, 67.32m), totales);
    }

    [Fact]
    public void CA15_Dor04_SinIvaIncluido_ElIvaSeRedondeaSobreLaSuma()
    {
        var totales = CalculadoraIva.Calcular(Cliente(Mayorista),
        [
            new LineaCalculo(2, 879.75m, 0.15m), // LAP-14
            new LineaCalculo(2, 196.55m, 0.15m), // MON-24
            new LineaCalculo(4, 7.04m, 0.15m),   // CAB-HDMI
        ]);

        // Por línea daría 263,93 + 58,97 + 4,22 = 327,12.
        Assert.Equal(new Totales(2180.76m, 327.11m, 2507.87m), totales);
    }

    [Fact]
    public void CA08_ClienteBloqueado_DevuelveFalla()
    {
        var resultado = Cliente(Minorista, bloqueado: true).ParaDocumento();

        Assert.False(resultado.Exito);
        Assert.Equal("El cliente está bloqueado", resultado.Error);
    }

    [Fact]
    public void CA08_ClienteSinBloqueo_DevuelveElCliente()
    {
        var cliente = Cliente(Minorista);

        var resultado = cliente.ParaDocumento();

        Assert.True(resultado.Exito);
        Assert.Same(cliente, resultado.Valor);
    }
}
