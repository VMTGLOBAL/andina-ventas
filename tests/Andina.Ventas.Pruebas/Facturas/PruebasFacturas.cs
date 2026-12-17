using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Andina.Ventas.Pruebas.Pedidos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Andina.Ventas.Pruebas.Facturas;

/// specs/facturas.md: facturar un pedido y consultar facturas.
public class PruebasFacturas
{
    readonly DoblesVentas _dobles = new();
    HttpClient? _api;
    HttpClient Api => _api ??= _dobles.Api();

    async Task<Pedido> CrearPedido(string cliente, params (string Producto, decimal Cantidad)[] lineas)
    {
        var respuesta = await Api.PostAsJsonAsync("/api/pedidos",
            new { cliente, lineas = lineas.Select(l => new { producto = l.Producto, cantidad = l.Cantidad }) });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return _dobles.Guardados[^1];
    }

    Task<HttpResponseMessage> Facturar(string numero) => Api.PostAsync($"/api/pedidos/{numero}/factura", null);

    static async Task<JsonElement> Json(HttpResponseMessage respuesta) =>
        await respuesta.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task CA01_FacturarUnPedidoPendiente_GuardaLaFacturaYLoMarcaFacturado()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 2));

        var respuesta = await Facturar(pedido.Numero);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal("/api/facturas/001-001-000000005", respuesta.Headers.Location?.ToString());
        Assert.Equal(
            """{"numero":"001-001-000000005","pedido":"PED-00004","subtotal":25.98,"iva":3.90,"total":29.88,"estadoPedido":"Facturado"}""",
            await respuesta.Content.ReadAsStringAsync());
        var factura = Assert.Single(_dobles.Facturas);
        Assert.Equal(("PED-00004", "3", "Hotel Mirador del Pacífico", DateOnly.FromDateTime(DateTime.Now)),
            (factura.Pedido, factura.Cliente, factura.NombreCliente, factura.Fecha));
        Assert.Equal(EstadoPedido.Facturado, pedido.Estado);
    }

    [Fact]
    public async Task CA02_SinEntrega_CreaPrimeroLaEntregaCompleta()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 2), ("MON-24", 1));

        await Facturar(pedido.Numero);

        var entrega = Assert.Single(_dobles.Entregas);
        Assert.Equal(pedido.Lineas, entrega.Lineas);
        Assert.Equal(entrega.Numero, Assert.Single(_dobles.Facturas).Entrega);
    }

    [Fact]
    public async Task CA02_SiElGuardadoFalla_NoQuedaNiLaEntregaNiLaFactura()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1));
        _dobles.FallaElProximoGuardado = true;

        var fallida = await Facturar(pedido.Numero);

        Assert.Equal(HttpStatusCode.InternalServerError, fallida.StatusCode);
        Assert.Empty(_dobles.Entregas);
        Assert.Empty(_dobles.Facturas);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
        // Los dos números quedaron libres.
        await Facturar(pedido.Numero);
        Assert.Equal(("NE-000003", "001-001-000000005"),
            (Assert.Single(_dobles.Entregas).Numero, Assert.Single(_dobles.Facturas).Numero));
    }

    [Fact]
    public async Task CA02_EntregaFacturaEstadoYNumeros_VanEnUnSoloGuardado()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1));
        var espia = new EspiaDeGuardado();
        await using var nuevo = new NuevoContext(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", new MySqlServerVersion(new Version(8, 0, 36)))
            .AddInterceptors(espia)
            .Options);
        nuevo.Attach(pedido);
        nuevo.Attach(new Numeracion { Tipo = TipoDocumento.NotaEntrega, Ultimo = 2 });
        nuevo.Attach(new Numeracion { Tipo = TipoDocumento.Factura, Ultimo = 4 });
        var numeracion = new ServicioNumeracion(_dobles, new ContadorDocumentos(nuevo));
        // La entrega se busca con un doble (no hay base); se guarda con el adaptador real.
        var entregas = new RepositorioEntregas(nuevo);
        var servicio = new ServicioFacturas(_dobles, _dobles, _dobles,
            new ServicioEntregas(_dobles, _dobles, entregas, numeracion, TimeProvider.System),
            new RepositorioFacturas(nuevo), numeracion, TimeProvider.System);

        var resultado = await servicio.FacturarAsync(pedido.Numero);

        Assert.True(resultado.Exito);
        Assert.Equal(
            ["entrega Added", "entrega_linea Added", "factura Added", "factura_linea Added",
                "numeracion Modified", "numeracion Modified", "pedido Modified"],
            Assert.Single(espia.Guardados).Where(e => !e.StartsWith("pedido_linea")));
    }

    [Fact]
    public async Task CA03_UnPedidoEntregado_UsaLaEntregaQueYaExiste()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1));
        await Api.PostAsync($"/api/pedidos/{pedido.Numero}/entrega", null);

        var respuesta = await Facturar(pedido.Numero);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var entrega = Assert.Single(_dobles.Entregas);
        Assert.Equal(("NE-000003", "NE-000003"), (entrega.Numero, Assert.Single(_dobles.Facturas).Entrega));
        Assert.Equal(EstadoPedido.Facturado, pedido.Estado);
    }

    [Fact]
    public async Task CA04_ElNumeroSigueAlUltimoDeLosDosSistemas()
    {
        var primero = await CrearPedido("3", ("MOU-INAL", 1));
        var segundo = await CrearPedido("3", ("MOU-INAL", 1));

        await Facturar(primero.Numero);
        await Facturar(segundo.Numero);

        Assert.Equal(["001-001-000000005", "001-001-000000006"], _dobles.Facturas.Select(f => f.Numero));
    }

    // CA-35 de pedidos: se factura lo que guardó el pedido, aunque los maestros hayan cambiado.
    [Fact]
    public async Task CA05_LosMontosYElClienteSonLosDelPedido()
    {
        var pedido = await CrearPedido("2", ("PAP-A4", 60));
        var i = _dobles.Clientes.FindIndex(c => c.Codigo == "2");
        _dobles.Clientes[i] = _dobles.Clientes[i] with { Nombre = "Otro nombre", Descuento = 0.5m };
        _dobles.Productos.RemoveAll(p => p.Codigo == "PAP-A4");

        var respuesta = await Facturar(pedido.Numero);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var factura = Assert.Single(_dobles.Facturas);
        Assert.Equal((pedido.Subtotal, pedido.Iva, pedido.Total), (factura.Subtotal, factura.Iva, factura.Total));
        Assert.Equal("Distribuidora Los Andes", factura.NombreCliente);
        Assert.Equal(pedido.Lineas, factura.Lineas);
    }

    [Theory]
    [InlineData("8", "LIB-CONT:2,PAP-A4:3,MOU-INAL:1", 63.24, 4.08, 67.32)]     // DOR-01
    [InlineData("2", "TON-85A:20,PAP-A4:60,TEC-USB:15", 1278.46, 191.77, 1470.23)] // DOR-02
    [InlineData("4", "MON-24:1,SRV-INST:2", 275.89, 0.00, 275.89)]                // DOR-03
    [InlineData("1", "LAP-14:2,MON-24:2,CAB-HDMI:4", 2180.76, 327.11, 2507.87)]   // DOR-04
    public async Task CA06_CasosDorados(string cliente, string lineas, double subtotal, double iva, double total)
    {
        var pedido = await CrearPedido(cliente,
            [.. lineas.Split(',').Select(l => l.Split(':')).Select(l => (l[0], decimal.Parse(l[1])))]);

        var factura = await Json(await Facturar(pedido.Numero));

        Assert.Equal(((decimal)subtotal, (decimal)iva, (decimal)total),
            (factura.GetProperty("subtotal").GetDecimal(), factura.GetProperty("iva").GetDecimal(),
                factura.GetProperty("total").GetDecimal()));
    }

    [Fact]
    public async Task CA07_FacturarDosVeces_Responde409YNoCreaNada()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1));
        await Facturar(pedido.Numero);

        var respuesta = await Facturar(pedido.Numero);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("El pedido ya está facturado", (await Json(respuesta)).GetProperty("error").GetString());
        Assert.Single(_dobles.Facturas);
        Assert.Single(_dobles.Entregas);
    }

    [Fact]
    public async Task CA08_UnPedidoQueNoExiste_Responde404()
    {
        var respuesta = await Facturar("PED-99999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("El pedido no existe", (await Json(respuesta)).GetProperty("error").GetString());
        Assert.Empty(_dobles.Facturas);
        Assert.Empty(_dobles.Entregas);
    }

    [Fact]
    public async Task CA09_LasLineasDeLaFacturaSonLasDelPedido()
    {
        var pedido = await CrearPedido("8", ("LIB-CONT", 2), ("PAP-A4", 3), ("MOU-INAL", 1));
        await Facturar(pedido.Numero);

        var delPedido = await Api.GetFromJsonAsync<JsonElement>($"/api/pedidos/{pedido.Numero}");
        var factura = await Api.GetFromJsonAsync<JsonElement>("/api/facturas/001-001-000000005");

        Assert.Equal(delPedido.GetProperty("lineas").GetRawText(), factura.GetProperty("lineas").GetRawText());
        Assert.Equal(["producto", "descripcion", "unidad", "cantidad", "precio", "descuento", "importe"],
            factura.GetProperty("lineas")[0].EnumerateObject().Select(p => p.Name));
        Assert.True(factura.GetProperty("ivaIncluido").GetBoolean());
        Assert.Equal(67.32m, factura.GetProperty("sumaLineas").GetDecimal());
    }

    [Fact]
    public async Task CA10_LaListaSaleDeLaMasNuevaALaMasVieja()
    {
        static Factura De(string numero, int dia) => new()
        {
            Numero = numero, Pedido = $"PED-{dia}", Entrega = $"NE-{dia}", Cliente = "3", NombreCliente = "Hotel",
            Fecha = new DateOnly(2026, 12, dia), IvaIncluido = true, SumaLineas = 11.50m, Subtotal = 10.00m,
            Iva = 1.50m, Total = 11.50m, Lineas = [],
        };
        _dobles.Facturas.AddRange([De("001-001-000000006", 2), De("001-001-000000005", 1), De("001-001-000000007", 3)]);

        var lista = await Api.GetFromJsonAsync<JsonElement>("/api/facturas");

        Assert.Equal(["001-001-000000007", "001-001-000000006", "001-001-000000005"],
            lista.EnumerateArray().Select(f => f.GetProperty("numero").GetString()));
        Assert.Equal(
            """{"numero":"001-001-000000007","pedido":"PED-3","nombreCliente":"Hotel","fecha":"2026-12-03","total":11.50}""",
            lista[0].GetRawText());
    }

    [Fact]
    public async Task CA11_ElDetalleAgregaMontosEstadoYLineas()
    {
        var pedido = await CrearPedido("3", ("MON-24", 1));
        await Facturar(pedido.Numero);

        var detalle = await Api.GetFromJsonAsync<JsonElement>("/api/facturas/001-001-000000005");

        Assert.Equal(
            ["numero", "pedido", "nombreCliente", "fecha", "total", "subtotal", "iva", "ivaIncluido", "sumaLineas",
                "estadoPedido", "lineas"],
            detalle.EnumerateObject().Select(p => p.Name));
        Assert.Equal((218.39m, 189.90m, 28.49m, "Facturado"),
            (detalle.GetProperty("total").GetDecimal(), detalle.GetProperty("subtotal").GetDecimal(),
                detalle.GetProperty("iva").GetDecimal(), detalle.GetProperty("estadoPedido").GetString()));
        Assert.Single(detalle.GetProperty("lineas").EnumerateArray());
    }

    [Fact]
    public async Task CA11_UnaFacturaQueNoExiste_Responde404()
    {
        var respuesta = await Api.GetAsync("/api/facturas/001-001-000000099");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("La factura no existe", (await Json(respuesta)).GetProperty("error").GetString());
    }

    // Por el API ya no se puede crear uno así (CA-44 de pedidos): se guarda directamente, como los anteriores a la regla.
    [Theory]
    [InlineData(EstadoPedido.Pendiente, 0)]
    [InlineData(EstadoPedido.Entregado, 0)]
    [InlineData(EstadoPedido.Pendiente, -1.15)]
    public async Task CA13_UnPedidoConTotalCeroOMenos_NoSeFactura(EstadoPedido estado, double total)
    {
        var pedido = new Pedido
        {
            Numero = "PED-00039", Cliente = "3", NombreCliente = "Hotel Mirador del Pacífico", Sucursal = "3",
            Fecha = new DateOnly(2026, 12, 16), Estado = estado, IvaIncluido = true, Exento = false,
            SumaLineas = (decimal)total, Subtotal = (decimal)total, Iva = 0m, Total = (decimal)total, Lineas = [],
        };
        _dobles.Guardados.Add(pedido);

        var respuesta = await Facturar(pedido.Numero);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
        Assert.Equal("El total debe ser mayor que 0", (await Json(respuesta)).GetProperty("error").GetString());
        Assert.Empty(_dobles.Facturas);
        Assert.Empty(_dobles.Entregas);
        Assert.Equal(estado, pedido.Estado);
    }

    sealed class EspiaDeGuardado : SaveChangesInterceptor
    {
        public List<string[]> Guardados { get; } = [];

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Guardados.Add([.. eventData.Context!.ChangeTracker.Entries()
                .Where(e => e.State != EntityState.Unchanged)
                .Select(e => $"{e.Metadata.GetTableName()} {e.State}")
                .Order()]);
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
        }
    }
}
