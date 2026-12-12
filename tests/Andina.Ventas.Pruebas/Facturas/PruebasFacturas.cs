using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Andina.Ventas.Pruebas.Pedidos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Andina.Ventas.Pruebas.Facturas;

public class PruebasFacturas
{
    static async Task<Pedido> PedidoGuardado(Doble doble, string cliente = "8", params LineaSolicitada[] lineas)
    {
        if (lineas.Length == 0) lineas = [new("MON-24", 1)];
        var resultado = await doble.Servicio().CrearAsync(new PedidoSolicitado(cliente, null, lineas));
        return resultado.Valor!;
    }

    static Task<HttpResponseMessage> Facturar(HttpClient api, string numero) =>
        api.PostAsync($"/api/pedidos/{Uri.EscapeDataString(numero)}/factura", null);

    static async Task<string?> Error(HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString();

    [Fact]
    public async Task CA01_FacturarUnPedidoPendiente_Responde201ConNumeroYMontos()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);

        var respuesta = await Facturar(ApiEnMemoria.Con(doble), pedido.Numero);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal(
            """{"numero":"001-001-000000001","pedido":"PED-00001","subtotal":189.90,"iva":28.49,"total":218.39,"estadoPedido":"Facturado"}""",
            await respuesta.Content.ReadAsStringAsync());
        var factura = Assert.Single(doble.Facturas);
        Assert.Equal(("001-001-000000001", "PED-00001", "Cliente 8", Datos.Hoy),
            (factura.Numero, factura.Pedido, factura.NombreCliente, factura.Fecha));
        Assert.Equal(EstadoPedido.Facturado, pedido.Estado);
    }

    [Fact]
    public async Task CA02_PedidoSinEntrega_CreaLaEntregaCompletaConLaFactura()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble, "8", new("LIB-CONT", 2), new("PAP-A4", 3));

        await doble.ServicioFacturas().FacturarAsync(pedido.Numero);

        var entrega = Assert.Single(doble.Entregas);
        Assert.Equal(("NE-000001", "PED-00001"), (entrega.Numero, entrega.Pedido));
        Assert.Equal([("LIB-CONT", 2m), ("PAP-A4", 3m)], entrega.Lineas.Select(l => (l.Producto, l.Cantidad)));
        Assert.Single(doble.Facturas);
    }

    /// Anota cada intento de guardar y no escribe en ninguna base.
    sealed class SinEscribir : SaveChangesInterceptor
    {
        public int Veces { get; private set; }
        public List<(string, EntityState)> Cambios { get; } = [];

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Veces++;
            Cambios.AddRange(eventData.Context!.ChangeTracker.Entries()
                .Where(e => e.State != EntityState.Unchanged).Select(e => (e.Metadata.GetTableName()!, e.State)));
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
        }
    }

    [Fact]
    public async Task CA02_EntregaFacturaYEstadoSeConfirmanEnUnaSolaTransaccion()
    {
        var espia = new SinEscribir();
        using var nuevo = new NuevoContext(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", new MySqlServerVersion(new Version(8, 0, 36)))
            .AddInterceptors(espia)
            .Options);
        var pedido = await PedidoGuardado(new Doble());
        nuevo.Attach(pedido); // como lo deja la lectura en la base
        var entrega = pedido.Entregar(Datos.Hoy).Valor!;
        entrega.Numero = "NE-000001";
        var factura = pedido.Facturar(Datos.Hoy).Valor!;
        factura.Numero = "001-001-000000001";

        await new RepositorioFacturas(nuevo).GuardarAsync(factura, entrega);

        Assert.Equal(1, espia.Veces);
        // CA-01: solo tablas del esquema nuevo; lo del legado se lee con LegadoContext.
        Assert.Equal(
            [
                ("entrega_lineas", EntityState.Added), ("entregas", EntityState.Added),
                ("factura_lineas", EntityState.Added), ("facturas", EntityState.Added),
                ("pedidos", EntityState.Modified),
            ],
            espia.Cambios.OrderBy(c => c.Item1, StringComparer.Ordinal));
    }

    [Fact]
    public async Task CA03_PedidoEntregado_UsaLaEntregaQueYaExiste()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        await doble.ServicioEntregas().EntregarAsync(pedido.Numero);

        var factura = await doble.ServicioFacturas().FacturarAsync(pedido.Numero);

        Assert.True(factura!.Exito, factura.Error);
        Assert.Single(doble.Entregas);
        Assert.Equal(1, doble.Contadores[TipoDocumento.NotaEntrega]);
        Assert.Equal(EstadoPedido.Facturado, pedido.Estado);
    }

    [Fact]
    public async Task CA04_UltimaFacturaDelLegado004_Recibe005()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        doble.Patron = "001-001-{000000001}";
        doble.ReferenciasDelLegado.AddRange(["001-001-000000003", "001-001-000000004"]);
        doble.Contadores[TipoDocumento.Factura] = 4;

        var factura = await doble.ServicioFacturas().FacturarAsync(pedido.Numero);

        Assert.Equal("001-001-000000005", factura!.Valor!.Numero);
    }

    [Fact]
    public async Task CA04_UltimaFacturaDelSistemaNuevoMayor_SigueLaDelNuevo()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        doble.ReferenciasDelLegado.Add("001-001-000000004");
        doble.Contadores[TipoDocumento.Factura] = 6;

        var factura = await doble.ServicioFacturas().FacturarAsync(pedido.Numero);

        Assert.Equal("001-001-000000007", factura!.Valor!.Numero);
    }

    [Fact]
    public async Task CA05_LosMontosDeLaFacturaSonLosDelPedido()
    {
        var doble = new Doble();
        // Precio y descuento del vendedor: la factura no vuelve a la lista de precios.
        var pedido = await PedidoGuardado(doble, "2", new LineaSolicitada("MON-24", 2, Precio: 100.00m, Descuento: 0.10m));

        var factura = (await doble.ServicioFacturas().FacturarAsync(pedido.Numero))!.Valor!;

        Assert.Equal((180.00m, 27.00m, 207.00m), (factura.Subtotal, factura.Iva, factura.Total));
        Assert.Equal((pedido.Subtotal, pedido.Iva, pedido.Total), (factura.Subtotal, factura.Iva, factura.Total));
    }

    [Theory]
    [InlineData("8", "LIB-CONT:2,PAP-A4:3,MOU-INAL:1", 63.24, 4.08, 67.32)] // DOR-01
    [InlineData("2", "TON-85A:20,PAP-A4:60,TEC-USB:15", 1278.46, 191.77, 1470.23)] // DOR-02
    [InlineData("4", "MON-24:1,SRV-INST:2", 275.89, 0.00, 275.89)] // DOR-03
    [InlineData("1", "LAP-14:2,MON-24:2,CAB-HDMI:4", 2180.76, 327.11, 2507.87)] // DOR-04
    public async Task CA06_CasosDorados_CrearYFacturarDaLosMontosDelLegado(string cliente, string lineas,
        double subtotal, double iva, double total)
    {
        var api = ApiEnMemoria.Con(new Doble());
        var pedido = await (await api.PostAsJsonAsync("/api/pedidos", new
        {
            cliente,
            lineas = lineas.Split(',').Select(l => l.Split(':'))
                .Select(l => new { producto = l[0], cantidad = int.Parse(l[1]) }).ToArray(),
        })).Content.ReadFromJsonAsync<JsonElement>();

        var respuesta = await Facturar(api, pedido.GetProperty("numero").GetString()!);
        var factura = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal((decimal)subtotal, factura.GetProperty("subtotal").GetDecimal());
        Assert.Equal((decimal)iva, factura.GetProperty("iva").GetDecimal());
        Assert.Equal((decimal)total, factura.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task CA07_PedidoYaFacturado_409SinCrearNada()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        var api = ApiEnMemoria.Con(doble);
        await Facturar(api, pedido.Numero);

        var respuesta = await Facturar(api, pedido.Numero);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("El pedido ya está facturado", await Error(respuesta));
        Assert.Single(doble.Facturas);
        Assert.Single(doble.Entregas);
        Assert.Equal(1, doble.Contadores[TipoDocumento.Factura]);
    }

    [Fact]
    public async Task CA08_PedidoQueNoExiste_404()
    {
        var doble = new Doble();

        var respuesta = await Facturar(ApiEnMemoria.Con(doble), "PED-99999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("El pedido no existe", await Error(respuesta));
        Assert.Empty(doble.Facturas);
    }

    [Fact]
    public async Task CA09_LasLineasDeLaFacturaSonLasDelPedido()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble, "2", new("TON-85A", 20), new("PAP-A4", 60));
        var api = ApiEnMemoria.Con(doble);
        await Facturar(api, pedido.Numero);

        var detalle = await api.GetFromJsonAsync<JsonElement>("/api/facturas/001-001-000000001");

        Assert.Equal(
            """[{"producto":"TON-85A","descripcion":"Producto TON-85A","cantidad":20,"precio":41.30,"precioSinIva":41.30,"descuento":0.05,"totalLinea":784.70},{"producto":"PAP-A4","descripcion":"Producto PAP-A4","cantidad":60,"precio":4.91,"precioSinIva":4.91,"descuento":0.05,"totalLinea":279.87}]""",
            detalle.GetProperty("lineas").GetRawText());
    }

    /// Una factura como vuelve de la base: cantidad, precio y descuento con decimales de más.
    static Factura Guardada(int id, string numero, DateOnly fecha) => new()
    {
        Id = id,
        Numero = numero,
        PedidoId = id,
        Pedido = $"PED-0000{id}",
        Cliente = "8",
        NombreCliente = "Cliente 8",
        Fecha = fecha,
        PreciosConIva = true,
        Subtotal = 189.90m,
        Iva = 28.49m,
        Total = 218.39m,
        Lineas =
        [
            new LineaFactura
            {
                Orden = 1, Producto = "MON-24", Descripcion = "Monitor", Cantidad = 1.0000m, Precio = 218.3900m,
                Descuento = 0.000000m, TarifaIva = 0.150000m, Importe = 218.39m,
            },
        ],
    };

    [Fact]
    public async Task CA10_Lista_DeLaMasNuevaALaMasVieja()
    {
        var doble = new Doble();
        doble.Facturas.AddRange(
        [
            Guardada(1, "001-001-000000005", new DateOnly(2026, 12, 11)),
            Guardada(2, "001-001-000000006", new DateOnly(2026, 12, 12)),
            Guardada(3, "001-001-000000007", new DateOnly(2026, 12, 10)),
            Guardada(4, "001-001-000000008", new DateOnly(2026, 12, 12)),
        ]);
        var api = ApiEnMemoria.Con(doble);

        var lista = await api.GetFromJsonAsync<JsonElement>("/api/facturas");

        Assert.Equal(["001-001-000000008", "001-001-000000006", "001-001-000000005", "001-001-000000007"],
            lista.EnumerateArray().Select(f => f.GetProperty("numero").GetString()));
        Assert.Equal(
            """{"numero":"001-001-000000008","pedido":"PED-00004","nombreCliente":"Cliente 8","fecha":"2026-12-12","total":218.39}""",
            lista[0].GetRawText());
    }

    [Fact]
    public async Task CA10_SinFacturas_LaListaSaleVacia() =>
        Assert.Equal("[]", await ApiEnMemoria.Con(new Doble()).GetStringAsync("/api/facturas"));

    [Fact]
    public async Task CA11_Detalle_AgregaSubtotalIvaEstadoDelPedidoYLineas()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        pedido.Estado = EstadoPedido.Facturado;
        doble.Facturas.Add(Guardada(1, "001-001-000000005", Datos.Hoy));

        var detalle = await ApiEnMemoria.Con(doble).GetStringAsync("/api/facturas/001-001-000000005");

        Assert.Equal(
            """{"numero":"001-001-000000005","pedido":"PED-00001","nombreCliente":"Cliente 8","fecha":"2026-12-12","total":218.39,"subtotal":189.90,"iva":28.49,"estadoPedido":"Facturado","lineas":[{"producto":"MON-24","descripcion":"Monitor","cantidad":1,"precio":218.39,"precioSinIva":189.90,"descuento":0,"totalLinea":218.39}]}""",
            detalle);
    }

    [Fact]
    public async Task CA11_FacturaQueNoExiste_404()
    {
        var respuesta = await ApiEnMemoria.Con(new Doble()).GetAsync("/api/facturas/001-001-000000099");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("La factura no existe", await Error(respuesta));
    }
}
