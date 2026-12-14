using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.BaseComun;

public class PruebasDominio
{
    static readonly ListaPrecios Minorista = new(1, "Minorista", IncluyeIva: true, Factor: 1m);

    static Cliente Cliente(bool exento = false, bool bloqueado = false) =>
        new("1", "Cliente de prueba", Minorista, Descuento: 0m, bloqueado, [new Sucursal("1", "Matriz", exento)]);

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
