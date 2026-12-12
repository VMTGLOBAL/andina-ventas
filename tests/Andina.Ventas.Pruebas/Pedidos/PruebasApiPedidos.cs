using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pedidos;

/// POST /api/pedidos en memoria, con dobles de los puertos.
public class PruebasApiPedidos
{
    static HttpClient Api(Doble doble) =>
        new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Nuevo:Migrar", "false");
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton<IRepositorioClientes>(doble);
                s.AddSingleton<IRepositorioProductos>(doble);
                s.AddSingleton<IReferenciasLegado>(doble);
                s.AddSingleton<IContadorDocumentos>(doble);
                s.AddSingleton<IRepositorioPedidos>(doble);
                s.AddSingleton<TimeProvider>(new RelojFijo());
            });
        }).CreateClient();

    static Task<HttpResponseMessage> Post(Doble doble, object cuerpo) =>
        Api(doble).PostAsJsonAsync("/api/pedidos", cuerpo);

    static object Peticion(string? cliente) =>
        new { cliente, lineas = new[] { new { producto = "MON-24", cantidad = 1 } } };

    static async Task RechazadoSinGuardar(Doble doble, HttpResponseMessage respuesta, string error)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
        Assert.Equal(error, (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
        Assert.Empty(doble.Guardados);
        Assert.Equal(0, doble.UltimoNumero);
    }

    [Fact]
    public async Task CA01_CrearPedido_GuardaYDevuelveNumeroYMontos()
    {
        var doble = new Doble();

        var respuesta = await Post(doble, new { cliente = "8", lineas = new[] { new { producto = "MON-24", cantidad = 1 } } });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal("""{"numero":"PED-00001","estado":"Pendiente","subtotal":189.90,"iva":28.49,"total":218.39,"avisos":[]}""",
            await respuesta.Content.ReadAsStringAsync());
        var guardado = Assert.Single(doble.Guardados);
        Assert.Equal(("PED-00001", "8", "Cliente 8"), (guardado.Numero, guardado.Cliente, guardado.NombreCliente));
        var linea = Assert.Single(guardado.Lineas);
        Assert.Equal(("MON-24", "Producto MON-24", 1m, 218.39m), (linea.Producto, linea.Descripcion, linea.Cantidad, linea.Precio));
    }

    sealed class SinEscribir : SaveChangesInterceptor
    {
        public List<string> Tablas { get; } = [];

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Tablas.AddRange(eventData.Context!.ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added).Select(e => e.Metadata.GetTableName()!));
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
        }
    }

    [Fact]
    public async Task CA01_ElPedidoSeGuardaEnAndinaNuevoConSusLineas()
    {
        var espia = new SinEscribir();
        using var nuevo = new NuevoContext(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", new MySqlServerVersion(new Version(8, 0, 36)))
            .AddInterceptors(espia)
            .Options);
        var doble = new Doble();
        var pedido = await doble.Servicio().CrearAsync(
            new PedidoSolicitado("8", null, [new LineaSolicitada("MON-24", 1), new LineaSolicitada("PAP-A4", 3)]));

        await new RepositorioPedidos(nuevo).GuardarAsync(pedido.Valor!);

        Assert.Equal(["pedido_lineas", "pedido_lineas", "pedidos"], espia.Tablas.Order());
    }

    [Fact]
    public async Task CA13_PeticionSinCliente_Responde422YNoGuarda()
    {
        var doble = new Doble();

        await RechazadoSinGuardar(doble, await Post(doble, Peticion(null)), "Falta el cliente");
    }

    [Fact]
    public async Task CA13_ClienteSinSucursal_Responde422YNoGuarda()
    {
        var doble = new Doble();

        await RechazadoSinGuardar(doble, await Post(doble, Peticion("9")), "Falta la sucursal");
    }

    [Fact]
    public async Task CA01_ClienteBloqueado_Responde422YNoGuarda()
    {
        var doble = new Doble();

        await RechazadoSinGuardar(doble, await Post(doble, Peticion("5")), "El cliente está bloqueado");
    }

    static object SinLineas => new { cliente = "8", lineas = Array.Empty<object>() };

    [Theory]
    [InlineData("""{"cliente":"8","lineas":[]}""")]
    [InlineData("""{"cliente":"8"}""")]
    public async Task CA14_SinLineas_Responde422YNoGuarda(string cuerpo)
    {
        var doble = new Doble();

        var respuesta = await Api(doble).PostAsync("/api/pedidos",
            new StringContent(cuerpo, Encoding.UTF8, "application/json"));

        await RechazadoSinGuardar(doble, respuesta, "El pedido no tiene líneas");
    }

    [Fact]
    public async Task CA15_CantidadNegativa_Responde422YNoGuarda()
    {
        var doble = new Doble();

        var respuesta = await Post(doble, new { cliente = "8", lineas = new[] { new { producto = "MON-24", cantidad = -1 } } });

        await RechazadoSinGuardar(doble, respuesta, "La cantidad no puede ser negativa");
    }

    [Fact]
    public async Task CA16_ProductoInexistente_Responde422YNoGuarda()
    {
        var doble = new Doble();

        var respuesta = await Post(doble, new { cliente = "8", lineas = new[] { new { producto = "NADA", cantidad = 1 } } });

        await RechazadoSinGuardar(doble, respuesta, "El producto NADA no existe");
    }

    [Fact]
    public async Task CA25_PrecioDescuentoSucursalYEntrega_LleganAlPedido()
    {
        var doble = new Doble();

        var respuesta = await Post(doble, new
        {
            cliente = "3",
            sucursal = "7",
            fechaEntrega = "2026-12-20",
            lineas = new[] { new { producto = "MON-24", cantidad = 2, precio = 100.00m, descuento = 0.10m } },
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var pedido = Assert.Single(doble.Guardados);
        Assert.Equal(("7", new DateOnly(2026, 12, 20), 180.00m), (pedido.Sucursal, pedido.FechaEntrega, pedido.Total));
    }

    [Fact]
    public async Task CA33_Calcular_DevuelveLineasYMontosSinGuardarNiConsumirNumero()
    {
        var doble = new Doble();

        var respuesta = await Api(doble).PostAsJsonAsync("/api/pedidos/calcular",
            new { cliente = "1", lineas = new[] { new { producto = "MON-24", cantidad = 3 } } });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(
            """{"lineas":[{"producto":"MON-24","descripcion":"Producto MON-24","cantidad":3,"precio":196.55,"importe":589.65}],"subtotal":589.65,"iva":88.45,"total":678.10}""",
            await respuesta.Content.ReadAsStringAsync());
        Assert.Empty(doble.Guardados);
        Assert.Equal(0, doble.UltimoNumero);
    }

    [Theory]
    [InlineData("8", "LIB-CONT:2,PAP-A4:3,MOU-INAL:1")]
    [InlineData("2", "TON-85A:20,PAP-A4:60,TEC-USB:15")]
    [InlineData("4", "MON-24:1,SRV-INST:2")]
    [InlineData("1", "LAP-14:2,MON-24:2,CAB-HDMI:4")]
    public async Task CA33_Calcular_DaLosMismosMontosQueCrear(string cliente, string lineas)
    {
        var api = Api(new Doble());
        var peticion = new
        {
            cliente,
            lineas = lineas.Split(',').Select(l => l.Split(':'))
                .Select(l => new { producto = l[0], cantidad = int.Parse(l[1]) }).ToArray(),
        };

        var calculado = await (await api.PostAsJsonAsync("/api/pedidos/calcular", peticion))
            .Content.ReadFromJsonAsync<JsonElement>();
        var creado = await (await api.PostAsJsonAsync("/api/pedidos", peticion))
            .Content.ReadFromJsonAsync<JsonElement>();

        foreach (var campo in new[] { "subtotal", "iva", "total" })
            Assert.Equal(creado.GetProperty(campo).GetRawText(), calculado.GetProperty(campo).GetRawText());
    }

    [Fact]
    public async Task CA33_Calcular_RechazaLoMismoQueCrear()
    {
        var doble = new Doble();
        var api = Api(doble);

        await RechazadoSinGuardar(doble, await api.PostAsJsonAsync("/api/pedidos/calcular", Peticion("5")),
            "El cliente está bloqueado");
        await RechazadoSinGuardar(doble, await api.PostAsJsonAsync("/api/pedidos/calcular", SinLineas),
            "El pedido no tiene líneas");
    }

    [Fact]
    public async Task CA34_SinPedidos_LaListaSaleVacia() =>
        Assert.Equal("[]", await Api(new Doble()).GetStringAsync("/api/pedidos"));

    [Fact]
    public async Task CA34_Lista_DelMasNuevoAlMasViejo()
    {
        var api = Api(new Doble());
        await api.PostAsJsonAsync("/api/pedidos", Peticion("8"));
        await api.PostAsJsonAsync("/api/pedidos", Peticion("1"));

        var lista = await api.GetStringAsync("/api/pedidos");

        Assert.Equal(
            """[{"numero":"PED-00002","cliente":"1","nombreCliente":"Cliente 1","fecha":"2026-12-12","estado":"Pendiente","total":226.03},{"numero":"PED-00001","cliente":"8","nombreCliente":"Cliente 8","fecha":"2026-12-12","estado":"Pendiente","total":218.39}]""",
            lista);
    }

    /// Un pedido como vuelve de la base: cantidad y precio con cuatro decimales.
    static Pedido Guardado(bool preciosConIva, decimal tarifa) => new()
    {
        Id = 1,
        Numero = "PED-00004",
        Cliente = "8",
        NombreCliente = "Cliente 8",
        Sucursal = "1",
        Fecha = Datos.Hoy,
        FechaEntrega = Datos.Hoy,
        PreciosConIva = preciosConIva,
        Subtotal = 570.00m,
        Iva = 85.17m,
        Total = 655.17m,
        Lineas =
        [
            new LineaPedido { Orden = 2, Producto = "LIB-CONT", Descripcion = "Libro", Cantidad = 2.5000m, Precio = 18.0000m, Importe = 45.00m },
            new LineaPedido { Orden = 1, Producto = "MON-24", Descripcion = "Monitor", Cantidad = 3.0000m, Precio = 218.3900m, TarifaIva = tarifa, Importe = 655.17m },
        ],
    };

    [Theory]
    [InlineData(true, 0.15, "189.90")] // con IVA incluido se le quita
    [InlineData(false, 0.15, "218.39")] // IVA aparte: el precio ya es sin IVA
    [InlineData(true, 0, "218.39")] // sin IVA que quitar (exento o tarifa 0)
    public async Task CA34_Detalle_AgregaLineasSubtotalIvaYVersion(bool preciosConIva, double tarifa, string sinIva)
    {
        var doble = new Doble();
        doble.Guardados.Add(Guardado(preciosConIva, (decimal)tarifa));

        var detalle = await Api(doble).GetStringAsync("/api/pedidos/PED-00004");

        Assert.Equal(
            """{"numero":"PED-00004","cliente":"8","nombreCliente":"Cliente 8","fecha":"2026-12-12","estado":"Pendiente","total":655.17,"lineas":[{"producto":"MON-24","descripcion":"Monitor","cantidad":3,"precioSinIva":SIN_IVA,"totalLinea":655.17},{"producto":"LIB-CONT","descripcion":"Libro","cantidad":2.5,"precioSinIva":18.00,"totalLinea":45.00}],"subtotal":570.00,"iva":85.17,"version":1}"""
                .Replace("SIN_IVA", sinIva),
            detalle);
    }

    [Fact]
    public async Task CA34_ClienteExento_LaLineaNoLlevaIvaQueQuitar()
    {
        var api = Api(new Doble());
        await api.PostAsJsonAsync("/api/pedidos", Peticion("4"));

        var detalle = await api.GetFromJsonAsync<JsonElement>("/api/pedidos/PED-00001");

        Assert.Equal(218.39m, detalle.GetProperty("lineas")[0].GetProperty("precioSinIva").GetDecimal());
    }

    [Fact]
    public async Task CA34_NumeroQueNoExiste_404()
    {
        var respuesta = await Api(new Doble()).GetAsync("/api/pedidos/PED-99999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("""{"error":"El pedido no existe"}""", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CA13_JsonQueNoSeLee_Responde400ConError()
    {
        var respuesta = await Api(new Doble()).PostAsync("/api/pedidos",
            new StringContent("{ \"cliente\": ", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(cuerpo.GetProperty("error").GetString()));
    }
}
