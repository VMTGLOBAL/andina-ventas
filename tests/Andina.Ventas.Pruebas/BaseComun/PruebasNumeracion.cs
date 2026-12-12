using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.BaseComun;

public class PruebasNumeracion
{
    sealed class LegadoDoble(string? patron, params string[] referencias) : IReferenciasLegado
    {
        public Task<string?> PatronAsync(TipoDocumento tipo, CancellationToken ct = default) =>
            Task.FromResult(patron);

        public Task<IReadOnlyList<string>> ReferenciasAsync(TipoDocumento tipo, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<string>>(referencias);
    }

    sealed class ContadorDoble(int ultimo = 0) : IContadorDocumentos
    {
        public int Ultimo { get; private set; } = ultimo;

        public Task<int> UltimoAsync(TipoDocumento tipo, CancellationToken ct = default) => Task.FromResult(Ultimo);

        public Task AnotarAsync(TipoDocumento tipo, int numero, CancellationToken ct = default)
        {
            Ultimo = numero;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CA07_UltimaFacturaDelLegado4_SiguienteEs5()
    {
        var contador = new ContadorDoble();
        var servicio = new ServicioNumeracion(
            new LegadoDoble("001-001-{000000001}", "001-001-000000001", "001-001-000000004", "001-001-000000002"),
            contador);

        var numero = await servicio.SiguienteAsync(TipoDocumento.Factura);

        Assert.Equal("001-001-000000005", numero);
        Assert.Equal(5, contador.Ultimo);
    }

    [Fact]
    public async Task CA07_UltimaFacturaDelSistemaNuevoEsMayor_SigueLaDelNuevo()
    {
        var servicio = new ServicioNumeracion(
            new LegadoDoble("001-001-{000000001}", "001-001-000000004"), new ContadorDoble(6));

        Assert.Equal("001-001-000000007", await servicio.SiguienteAsync(TipoDocumento.Factura));
        Assert.Equal("001-001-000000008", await servicio.SiguienteAsync(TipoDocumento.Factura));
    }

    [Theory]
    [InlineData(TipoDocumento.Factura, "001-001-000000001")]
    [InlineData(TipoDocumento.Pedido, "PED-00001")]
    [InlineData(TipoDocumento.Cotizacion, "COT-00001")]
    public async Task CA07_SinDocumentosNiPatron_EmpiezaEnUno(TipoDocumento tipo, string esperado)
    {
        var servicio = new ServicioNumeracion(new LegadoDoble(patron: null), new ContadorDoble());

        Assert.Equal(esperado, await servicio.SiguienteAsync(tipo));
    }

    [Fact]
    public async Task CA07_ReferenciasConOtroFormato_NoCuentan()
    {
        var servicio = new ServicioNumeracion(
            new LegadoDoble("PED-{00001}", "PED-00003", "auto", "999"), new ContadorDoble());

        Assert.Equal("PED-00004", await servicio.SiguienteAsync(TipoDocumento.Pedido));
    }
}
