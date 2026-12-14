using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Andina.Ventas.Pruebas.Pedidos;

/// specs/pedidos.md, crear un pedido.
public class PruebasPedidos
{
    readonly DoblesVentas _dobles = new();

    async Task<(HttpResponseMessage Respuesta, JsonElement Cuerpo)> Enviar(object pedido)
    {
        var respuesta = await _dobles.Api().PostAsJsonAsync("/api/pedidos", pedido);
        return (respuesta, await respuesta.Content.ReadFromJsonAsync<JsonElement>());
    }

    async Task<Pedido> Crear(string cliente, params (string Producto, decimal Cantidad)[] lineas)
    {
        var (respuesta, cuerpo) = await Enviar(new
        {
            cliente,
            lineas = lineas.Select(l => new { producto = l.Producto, cantidad = l.Cantidad }),
        });
        Assert.True(respuesta.StatusCode == HttpStatusCode.Created, $"{respuesta.StatusCode}: {cuerpo}");
        return _dobles.Guardados[^1];
    }

    static (decimal, decimal, decimal) Montos(Pedido p) => (p.Subtotal, p.Iva, p.Total);

    [Fact]
    public async Task CA01_CrearPedido_LoGuardaYDevuelveNumeroYMontos()
    {
        var (respuesta, cuerpo) = await Enviar(new
        {
            cliente = "3",
            fechaEntrega = "2026-12-20",
            lineas = new[] { new { producto = "MOU-INAL", cantidad = 2 } },
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal("/api/pedidos/PED-00004", respuesta.Headers.Location?.ToString());
        Assert.Equal(
            """{"numero":"PED-00004","estado":"Pendiente","subtotal":25.98,"iva":3.90,"total":29.88,"avisos":[]}""",
            cuerpo.GetRawText());

        var pedido = Assert.Single(_dobles.Guardados);
        Assert.Equal(("PED-00004", "3", "Hotel Mirador del Pacífico", "3"),
            (pedido.Numero, pedido.Cliente, pedido.NombreCliente, pedido.Sucursal));
        Assert.Equal(DateOnly.FromDateTime(DateTime.Now), pedido.Fecha);
        Assert.Equal(new DateOnly(2026, 12, 20), pedido.FechaEntrega);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
        Assert.Equal(new LineaDocumento("MOU-INAL", "Descripción de MOU-INAL", "und", 2, 14.94m, 0m, 0.15m, 29.88m),
            Assert.Single(pedido.Lineas));
    }

    [Fact]
    public async Task CA01_ElPedidoSeGuardaEnElEsquemaNuevo()
    {
        var espia = new EspiaDeGuardado();
        await using var nuevo = new NuevoContext(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", new MySqlServerVersion(new Version(8, 0, 36)))
            .AddInterceptors(espia)
            .Options);
        var pedido = await Crear("3", ("MOU-INAL", 2), ("MON-24", 1));

        await new RepositorioPedidos(nuevo).GuardarAsync(pedido);

        Assert.Equal(["pedido", "pedido_linea", "pedido_linea"], espia.Agregadas);
    }

    sealed class EspiaDeGuardado : SaveChangesInterceptor
    {
        public string[] Agregadas { get; private set; } = [];

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Agregadas = [.. eventData.Context!.ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added)
                .Select(e => e.Metadata.GetTableName()!)
                .Order()];
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
        }
    }

    [Fact]
    public async Task CA03_ElNumeroSigueAlUltimoDeLosDosSistemas()
    {
        var primero = await Crear("3", ("MOU-INAL", 1));
        var segundo = await Crear("3", ("MOU-INAL", 1));

        Assert.Equal(("PED-00004", "PED-00005"), (primero.Numero, segundo.Numero));
    }

    [Fact]
    public async Task CA04_ListaMinorista_ElPrecioTraeElIva()
    {
        var pedido = await Crear("3", ("MON-24", 1));

        Assert.Equal(218.39m, Assert.Single(pedido.Lineas).Precio);
        Assert.True(pedido.IvaIncluido);
        Assert.Equal((189.90m, 28.49m, 218.39m), Montos(pedido));
    }

    [Fact]
    public async Task CA05_ListaMayorista_PrecioDerivadoMasIva()
    {
        var pedido = await Crear("1", ("LAP-14", 1));

        Assert.Equal(879.75m, Assert.Single(pedido.Lineas).Precio);
        Assert.False(pedido.IvaIncluido);
        Assert.Equal((879.75m, 131.96m, 1011.71m), Montos(pedido));
    }

    [Fact]
    public async Task CA06_ClienteExento_MismoPrecioSinIva()
    {
        var pedido = await Crear("4", ("MON-24", 1));

        Assert.True(pedido.Exento);
        Assert.Equal(218.39m, Assert.Single(pedido.Lineas).Precio);
        Assert.Equal((218.39m, 0.00m, 218.39m), Montos(pedido));
    }

    [Theory]
    [InlineData("3", 36.00, 0.00)]
    [InlineData("1", 32.40, 0.00)]
    public async Task CA07_ProductoDeTarifaCero_NoGeneraIva(string cliente, double total, double iva)
    {
        var pedido = await Crear(cliente, ("LIB-CONT", 2));

        Assert.Equal(((decimal)total, (decimal)iva, (decimal)total), Montos(pedido));
    }

    [Fact]
    public async Task CA07_EnUnPedidoMixto_SoloLaLineaGravadaLlevaIva()
    {
        var pedido = await Crear("1", ("LIB-CONT", 2), ("LAP-14", 1));

        Assert.Equal(131.96m, pedido.Iva);
    }

    [Fact]
    public async Task CA08_ElDescuentoDelClienteVaEnCadaLinea()
    {
        var pedido = await Crear("2", ("TON-85A", 1), ("PAP-A4", 1), ("TEC-USB", 1));

        Assert.All(pedido.Lineas, l => Assert.Equal(0.05m, l.Descuento));
    }

    [Fact]
    public async Task CA09_TotalDeLinea_CantidadPorPrecioMenosDescuento()
    {
        // 15 × 15,01 × 0,95 = 213,8925
        var linea = Assert.Single((await Crear("2", ("TEC-USB", 15))).Lineas);

        Assert.Equal((15m, 15.01m, 0.05m, 213.89m), (linea.Cantidad, linea.Precio, linea.Descuento, linea.Importe));
    }

    [Fact]
    public async Task CA10_DOR04_ElIvaVaSobreLaSuma()
    {
        var pedido = await Crear("1", ("LAP-14", 2), ("MON-24", 2), ("CAB-HDMI", 4));

        Assert.Equal((2180.76m, 327.11m, 2507.87m), Montos(pedido));
    }

    [Fact]
    public async Task CA11_DOR01_ConIvaIncluido_ElIvaSaleDeLosNetos()
    {
        var pedido = await Crear("8", ("LIB-CONT", 2), ("PAP-A4", 3), ("MOU-INAL", 1));

        Assert.Equal((63.24m, 4.08m, 67.32m), Montos(pedido));
    }

    [Theory]
    [InlineData("3", "MON-24")]
    [InlineData("1", "LAP-14")]
    [InlineData("4", "MON-24")]
    public async Task CA12_SubtotalEsTotalMenosIva(string cliente, string producto)
    {
        var (_, cuerpo) = await Enviar(new { cliente, lineas = new[] { new { producto, cantidad = 7 } } });

        Assert.Equal(cuerpo.GetProperty("total").GetDecimal() - cuerpo.GetProperty("iva").GetDecimal(),
            cuerpo.GetProperty("subtotal").GetDecimal());
    }

    [Fact]
    public async Task CA12_LaSumaDeLineasSeGuardaAparteDelSubtotal()
    {
        var pedido = await Crear("3", ("MON-24", 1));

        Assert.Equal((218.39m, 189.90m), (pedido.SumaLineas, pedido.Subtotal));
    }

    // Casos dorados (docs/casos-dorados.md); DOR-01 y DOR-04 están en CA-11 y CA-10.
    [Fact]
    public async Task DOR02_MayoristaConDescuento()
    {
        var pedido = await Crear("2", ("TON-85A", 20), ("PAP-A4", 60), ("TEC-USB", 15));

        Assert.Equal((1278.46m, 191.77m, 1470.23m), Montos(pedido));
    }

    [Fact]
    public async Task DOR03_ClienteExento()
    {
        var pedido = await Crear("4", ("MON-24", 1), ("SRV-INST", 2));

        Assert.Equal((275.89m, 0.00m, 275.89m), Montos(pedido));
    }
}
