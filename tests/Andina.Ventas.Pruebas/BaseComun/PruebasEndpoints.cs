using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.BaseComun;

/// El API en memoria con dobles de los puertos: no se conecta a ninguna base.
public class PruebasEndpoints
{
    static readonly ListaPrecios Minorista = new(1, "Minorista", true, 1m);
    static readonly ListaPrecios Mayorista = new(2, "Mayorista", false, 0.9m);

    static readonly Cliente[] Ocho = [.. Enumerable.Range(1, 8).Select(i =>
        new Cliente($"{i}", $"Cliente {i}", Minorista, 0.05m, Bloqueado: i == 5,
            [new Sucursal($"{i}", "Matriz", Exenta: i == 4)]))];

    static readonly Producto[] Diez = [.. Enumerable.Range(1, 10).Select(i =>
        new Producto($"P-{i:00}", $"Producto {i}", "und", 0.15m, [new PrecioProducto(1, 11.50m)]))];

    static readonly Producto Mon24 = new("MON-24", "Monitor", "und", 0.15m, [new PrecioProducto(1, 218.39m)]);
    static readonly Producto LibCont = new("LIB-CONT", "Libro", "und", 0m, [new PrecioProducto(1, 18.00m)]);

    sealed class Doble(bool legado = true, bool nuevo = true)
        : IRepositorioClientes, IRepositorioProductos, IRepositorioListas, IComprobadorBases
    {
        Task<IReadOnlyList<Cliente>> IRepositorioClientes.TodosAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Cliente>>(Ocho);

        Task<Cliente?> IRepositorioClientes.BuscarAsync(string codigo, CancellationToken ct) =>
            Task.FromResult(Ocho.FirstOrDefault(c => c.Codigo == codigo));

        Task<IReadOnlyList<Producto>> IRepositorioProductos.TodosAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Producto>>(Diez);

        Task<Producto?> IRepositorioProductos.BuscarAsync(string codigo, CancellationToken ct) =>
            Task.FromResult(Diez.Append(Mon24).Append(LibCont).FirstOrDefault(p => p.Codigo == codigo));

        public Task<ListaPrecios?> BuscarPorNombreAsync(string nombre, CancellationToken ct) =>
            Task.FromResult(new[] { Minorista, Mayorista }
                .FirstOrDefault(l => l.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)));

        public Task<EstadoBases> ComprobarAsync(CancellationToken ct) =>
            Task.FromResult(new EstadoBases(legado, nuevo));
    }

    static HttpClient Api(Doble? doble = null)
    {
        var d = doble ?? new Doble();
        return new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Nuevo:Migrar", "false");
            b.UseSetting("Api:Clave", ApiDePrueba.Clave);
            b.UseSetting("Claves:Firma", ApiDePrueba.Firma);
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton<IRepositorioClientes>(d);
                s.AddSingleton<IRepositorioProductos>(d);
                s.AddSingleton<IRepositorioListas>(d);
                s.AddSingleton<IComprobadorBases>(d);
            });
        }).CreateClient().ConClave();
    }

    [Fact]
    public async Task CA09_GetClientes_DevuelveLosOchoClientes()
    {
        var clientes = await Api().GetFromJsonAsync<JsonElement>("/api/clientes");

        Assert.Equal(8, clientes.GetArrayLength());
        var primero = clientes[0];
        Assert.Equal("1", primero.GetProperty("codigo").GetString());
        Assert.Equal("Cliente 1", primero.GetProperty("nombre").GetString());
        Assert.Equal("Minorista", primero.GetProperty("lista").GetString());
        Assert.Equal(0.05m, primero.GetProperty("descuento").GetDecimal());
        Assert.False(primero.GetProperty("exento").GetBoolean());
        Assert.False(primero.GetProperty("bloqueado").GetBoolean());
    }

    [Fact]
    public async Task CA09_GetProductos_DevuelveLosDiezProductos()
    {
        var productos = await Api().GetFromJsonAsync<JsonElement>("/api/productos");

        Assert.Equal(10, productos.GetArrayLength());
        Assert.Equal("P-01", productos[0].GetProperty("codigo").GetString());
        Assert.Equal("Producto 1", productos[0].GetProperty("descripcion").GetString());
        Assert.Equal(0.15m, productos[0].GetProperty("tarifaIva").GetDecimal());
    }

    [Theory]
    [InlineData("/api/clientes/3", HttpStatusCode.OK)]
    [InlineData("/api/clientes/99", HttpStatusCode.NotFound)]
    [InlineData("/api/productos/P-02", HttpStatusCode.OK)]
    [InlineData("/api/productos/NADA", HttpStatusCode.NotFound)]
    public async Task CA09_PorCodigo_DevuelveUnoO404(string ruta, HttpStatusCode esperado) =>
        Assert.Equal(esperado, (await Api().GetAsync(ruta)).StatusCode);

    [Theory]
    [InlineData("minorista", 189.90, 28.49, 218.39)]
    [InlineData("mayorista", 196.55, 29.48, 226.03)]
    public async Task CA16_GetPreciosDeMon24_DevuelveSinIvaIvaYFinal(string lista, double sinIva, double iva, double final)
    {
        var precio = await Api().GetFromJsonAsync<JsonElement>($"/api/precios?producto=MON-24&lista={lista}");

        Assert.Equal((decimal)sinIva, precio.GetProperty("sinIva").GetDecimal());
        Assert.Equal((decimal)iva, precio.GetProperty("iva").GetDecimal());
        Assert.Equal((decimal)final, precio.GetProperty("final").GetDecimal());
    }

    [Theory]
    [InlineData("minorista", 18.00)]
    [InlineData("mayorista", 16.20)]
    public async Task CA21_GetPreciosDeTarifaCero_IvaCeroYSinIvaIgualAFinal(string lista, double esperado)
    {
        var precio = await Api().GetFromJsonAsync<JsonElement>($"/api/precios?producto=LIB-CONT&lista={lista}");

        Assert.Equal((decimal)esperado, precio.GetProperty("final").GetDecimal());
        Assert.Equal((decimal)esperado, precio.GetProperty("sinIva").GetDecimal());
        Assert.Equal(0.00m, precio.GetProperty("iva").GetDecimal());
    }

    [Theory]
    [InlineData("producto=NADA&lista=minorista", HttpStatusCode.NotFound)]
    [InlineData("producto=P-01&lista=otra", HttpStatusCode.BadRequest)]
    [InlineData("producto=P-01", HttpStatusCode.BadRequest)]
    public async Task CA05_GetPrecios_RechazaDatosMalos(string consulta, HttpStatusCode esperado) =>
        Assert.Equal(esperado, (await Api().GetAsync($"/api/precios?{consulta}")).StatusCode);

    [Theory]
    [InlineData(true, true, HttpStatusCode.OK, "ok", "ok")]
    [InlineData(false, true, HttpStatusCode.ServiceUnavailable, "error", "ok")]
    [InlineData(true, false, HttpStatusCode.ServiceUnavailable, "ok", "error")]
    public async Task CA13_Salud_DiceCualBaseNoResponde(bool legado, bool nuevo, HttpStatusCode codigo,
        string estadoLegado, string estadoNuevo)
    {
        var respuesta = await Api(new Doble(legado, nuevo)).GetAsync("/api/salud");
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(codigo, respuesta.StatusCode);
        Assert.Equal(estadoLegado, cuerpo.GetProperty("legado").GetString());
        Assert.Equal(estadoNuevo, cuerpo.GetProperty("nuevo").GetString());
    }

    [Fact]
    public async Task CA13_SaludConLasBasesCaidas_Responde503SinReventar()
    {
        // Sin dobles: el adaptador real contra un puerto donde no hay nada.
        var api = new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Nuevo:Migrar", "false");
            b.UseSetting("Api:Clave", ApiDePrueba.Clave);
            b.UseSetting("Claves:Firma", ApiDePrueba.Firma);
            b.UseSetting("ConnectionStrings:Legado", "Server=127.0.0.1;Port=1;User=x;Password=x;Database=fa_legado;Connection Timeout=2");
            b.UseSetting("ConnectionStrings:Nuevo", "Server=127.0.0.1;Port=1;User=x;Password=x;Database=andina_nuevo;Connection Timeout=2");
        }).CreateClient();

        var respuesta = await api.GetAsync("/api/salud");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, respuesta.StatusCode);
        Assert.Equal("""{"legado":"error","nuevo":"error"}""", await respuesta.Content.ReadAsStringAsync());
    }
}
