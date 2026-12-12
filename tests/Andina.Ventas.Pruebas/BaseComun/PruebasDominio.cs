using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.BaseComun;

public class PruebasDominio
{
    static readonly ListaPrecios Minorista = new(1, "Minorista", IncluyeIva: true, Factor: 1m);
    static readonly ListaPrecios Mayorista = new(2, "Mayorista", IncluyeIva: false, Factor: 0.9m);

    static Producto Producto(decimal tarifa, decimal precio, bool conIva) =>
        new("P-1", "Producto de prueba", tarifa, [new PrecioProducto(1, precio, conIva)]);

    static Cliente Cliente(bool exento = false, bool bloqueado = false) =>
        new("1", "Cliente de prueba", Minorista, Descuento: 0m, exento, bloqueado);

    [Fact]
    public void CA02_TarifaQuince_TresUnidadesDeDiez_Iva450YTotal3450()
    {
        var producto = Producto(0.15m, 10.00m, conIva: false);

        var totales = CalculadoraIva.Calcular(Cliente(),
            [new LineaCalculo(3, Minorista.PrecioSinIva(producto)!.Value, producto.TarifaIva)]);

        Assert.Equal(new Totales(30.00m, 4.50m, 34.50m), totales);
    }

    [Fact]
    public void CA03_TarifaCero_NoGeneraIva()
    {
        var totales = CalculadoraIva.Calcular(Cliente(), [new LineaCalculo(3, 10.00m, 0m)]);

        Assert.Equal(new Totales(30.00m, 0.00m, 30.00m), totales);
    }

    [Theory]
    [InlineData(0.15)]
    [InlineData(0)]
    public void CA04_ClienteExento_NoPagaIvaYTomaElPrecioSinIva(double tarifa)
    {
        var producto = Producto((decimal)tarifa, 11.50m, conIva: true);
        var sinIva = Minorista.PrecioSinIva(producto)!.Value;

        var totales = CalculadoraIva.Calcular(Cliente(exento: true),
            [new LineaCalculo(1, sinIva, producto.TarifaIva)]);

        Assert.Equal(0.00m, totales.Iva);
        Assert.Equal(totales.Subtotal, totales.Total);
        Assert.Equal(tarifa == 0 ? 11.50m : 10.00m, totales.Total);
    }

    [Fact]
    public void CA05_ListaMinorista_QuitaElIvaDelPrecio()
    {
        var producto = Producto(0.15m, 11.50m, conIva: true);

        Assert.Equal(10.00m, Dinero.Redondear(Minorista.PrecioSinIva(producto)!.Value));
    }

    [Theory]
    [InlineData(10.00, false)]
    [InlineData(11.50, true)]
    public void CA06_ListaMayorista_AplicaElFactorSobreElPrecioSinIva(double precioBase, bool conIva)
    {
        var producto = Producto(0.15m, (decimal)precioBase, conIva);

        Assert.Equal(9.00m, Dinero.Redondear(Mayorista.PrecioSinIva(producto)!.Value));
    }

    [Fact]
    public void CA06_PrecioPropioDeLaLista_NoVuelveAAplicarElFactor()
    {
        var producto = new Producto("P-1", "x", 0.15m,
            [new PrecioProducto(1, 11.50m, true), new PrecioProducto(2, 8.00m, false)]);

        Assert.Equal(8.00m, Mayorista.PrecioSinIva(producto));
    }

    [Fact]
    public void CA02_Redondeo_AlTotalDeCadaLineaYAlIvaDelDocumento()
    {
        // Líneas de 1,005 cada una: se redondean a 1,01 (lejos de cero) y el IVA sale de la suma.
        var totales = CalculadoraIva.Calcular(Cliente(),
            [new LineaCalculo(1, 1.005m, 0.15m), new LineaCalculo(1, 1.005m, 0.15m)]);

        Assert.Equal(new Totales(2.02m, 0.30m, 2.32m), totales);
    }

    [Fact]
    public void CA08_ClienteBloqueado_DevuelveFalla()
    {
        var resultado = Cliente(bloqueado: true).ParaDocumento();

        Assert.False(resultado.Exito);
        Assert.Equal("El cliente está bloqueado", resultado.Error);
    }

    [Fact]
    public void CA08_ClienteSinBloqueo_DevuelveElCliente()
    {
        var cliente = Cliente();

        var resultado = cliente.ParaDocumento();

        Assert.True(resultado.Exito);
        Assert.Same(cliente, resultado.Valor);
    }
}
