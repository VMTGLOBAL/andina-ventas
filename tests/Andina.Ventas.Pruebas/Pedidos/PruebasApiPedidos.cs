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
