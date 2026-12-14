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

    /// Cada tipo de documento con su patrón y sus referencias, como en 0_reflines.
    sealed class LegadoPorTipo(bool conPatron) : IReferenciasLegado
    {
        static readonly Dictionary<TipoDocumento, (string Patron, string[] Referencias)> Datos = new()
        {
            [TipoDocumento.Pedido] = ("PED-{00001}", ["PED-00001", "PED-00003", "PED-00002"]),
            [TipoDocumento.Cotizacion] = ("COT-{00001}", ["COT-00002", "COT-00001"]),
            [TipoDocumento.NotaEntrega] = ("NE-{000001}", ["NE-000001", "NE-000002"]),
        };

        public Task<string?> PatronAsync(TipoDocumento tipo, CancellationToken ct = default) =>
            Task.FromResult(conPatron ? Datos[tipo].Patron : null);

        public Task<IReadOnlyList<string>> ReferenciasAsync(TipoDocumento tipo, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<string>>(Datos[tipo].Referencias);
    }

    // Sin patrón en 0_reflines se usa el mismo formato del legado.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CA25_SiguienteNumeroDeCadaTipo(bool conPatron)
    {
        var legado = new LegadoPorTipo(conPatron);

        Task<string> Siguiente(TipoDocumento tipo) =>
            new ServicioNumeracion(legado, new ContadorDoble()).SiguienteAsync(tipo);

        Assert.Equal("PED-00004", await Siguiente(TipoDocumento.Pedido));
        Assert.Equal("COT-00003", await Siguiente(TipoDocumento.Cotizacion));
        Assert.Equal("NE-000003", await Siguiente(TipoDocumento.NotaEntrega));
    }

    [Fact]
    public async Task CA07_ReferenciasConOtroFormato_NoCuentan()
    {
        var servicio = new ServicioNumeracion(
            new LegadoDoble("PED-{00001}", "PED-00003", "auto", "999"), new ContadorDoble());

        Assert.Equal("PED-00004", await servicio.SiguienteAsync(TipoDocumento.Pedido));
    }
}
