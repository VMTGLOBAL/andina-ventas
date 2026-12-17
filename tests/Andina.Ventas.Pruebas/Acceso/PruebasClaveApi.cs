using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Andina.Ventas.Pruebas.Pedidos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Andina.Ventas.Pruebas.Acceso;

/// specs/acceso.md, clave del API: CA-18 a CA-21.
public class PruebasClaveApi
{
    readonly DoblesVentas _dobles = new();

    sealed class BasesBien : IComprobadorBases
    {
        public Task<EstadoBases> ComprobarAsync(CancellationToken ct = default) => Task.FromResult(new EstadoBases(true, true));
    }

    static async Task<HttpResponseMessage> Enviar(HttpClient api, string metodo, string ruta, string? clave,
        string json = "{}")
    {
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);
        if (metodo != "GET") peticion.Content = new StringContent(json, Encoding.UTF8, "application/json");
        if (clave is not null) peticion.Headers.TryAddWithoutValidation("X-Api-Key", clave);
        return await api.SendAsync(peticion);
    }

    const string UnPedido = """{ "cliente": "3", "lineas": [ { "producto": "MOU-INAL", "cantidad": 1 } ] }""";

    [Fact]
    public async Task CA18_SinLaClaveOConOtra_TodaRutaDeApiResponde401_SalvoGetSalud()
    {
        using var fabrica = _dobles.Fabrica().WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<IComprobadorBases, BasesBien>()));
        var api = fabrica.CreateClient();

        // Las rutas salen del propio API: una ruta nueva entra sola en esta prueba.
        var rutas = fabrica.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(e => e.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
                .Select(m => (Metodo: m, Ruta: "/" + e.RoutePattern.RawText!.TrimStart('/'))))
            .Where(r => r != ("GET", "/api/salud"))
            .Select(r => (r.Metodo, Ruta: System.Text.RegularExpressions.Regex.Replace(r.Ruta, @"\{[^}]+\}", "X-1")))
            .Append(("GET", "/API/pedidos"))
            .Append(("POST", "/api/salud"))
            .ToList();
        Assert.Contains(("POST", "/api/sesion"), rutas);
        Assert.Contains(("POST", "/api/pedidos/X-1/factura"), rutas);
        Assert.Contains(("GET", "/api/clientes/buscar"), rutas);

        string?[] clavesMalas = [null, "", "otra", ApiDePrueba.Clave + "x", ApiDePrueba.Clave[..^1]];
        foreach (var (metodo, ruta) in rutas)
            foreach (var clave in clavesMalas)
            {
                var respuesta = await Enviar(api, metodo, ruta, clave, UnPedido);
                var caso = $"{metodo} {ruta} con la clave «{clave ?? "(sin encabezado)"}»";

                Assert.True(respuesta.StatusCode == HttpStatusCode.Unauthorized, $"{caso}: {(int)respuesta.StatusCode}");
                Assert.Equal("""{"error":"No autorizado"}""", await respuesta.Content.ReadAsStringAsync());
            }

        // No se ejecutó ninguna ruta: nada guardado ni número consumido.
        Assert.Empty(_dobles.Guardados);
        Assert.Equal(0, _dobles.UltimoNumero);

        Assert.Equal(HttpStatusCode.OK, (await Enviar(api, "GET", "/api/salud", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Enviar(api, "GET", "/api/pedidos", ApiDePrueba.Clave)).StatusCode);
        Assert.Equal(HttpStatusCode.Created,
            (await Enviar(api, "POST", "/api/pedidos", ApiDePrueba.Clave, UnPedido)).StatusCode);
    }

    // Que la comparación sea de tiempo constante no se ve desde fuera: se comprueba en el código.
    [Fact]
    public void CA19_LaComparacionUsaFixedTimeEqualsSobreElSha256()
    {
        var raiz = new DirectoryInfo(AppContext.BaseDirectory);
        while (raiz is not null && !File.Exists(Path.Combine(raiz.FullName, "Andina.Ventas.slnx"))) raiz = raiz.Parent;
        var archivo = Path.Combine(raiz!.FullName, "src", "Andina.Ventas.Api", "ClaveApi.cs");

        Assert.True(File.Exists(archivo), $"No existe {archivo}");
        var codigo = File.ReadAllText(archivo);
        Assert.Contains("CryptographicOperations.FixedTimeEquals(", codigo);
        Assert.Contains("SHA256.HashData(", codigo);
        Assert.DoesNotContain("string.Equals(", codigo);
        Assert.DoesNotContain("SequenceEqual", codigo);
        Assert.DoesNotMatch(@"(recibida|clave)\s*[!=]=\s*(recibida|clave|esperada)", codigo);
    }

    [Fact]
    public void CA20_SinApiClave_ElApiNoArranca()
    {
        foreach (var valor in new[] { null, "", "   " })
        {
            using var fabrica = new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
            {
                b.UseSetting("Nuevo:Migrar", "false");
                b.UseSetting("Api:Clave", valor);
            });

            var error = Record.Exception(() => fabrica.CreateClient());

            Assert.True(error is not null, $"El API arrancó con Api:Clave = «{valor ?? "(sin definir)"}»");
            Assert.Contains("Api:Clave", error.ToString());
        }
    }

    sealed class Registro : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Lineas { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            Lineas.Enqueue(Texto(state));
            return null;
        }
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Lineas.Enqueue($"{formatter(state, exception)} {Texto(state)} {exception}");
        public void Dispose() { }

        static string Texto<T>(T state) => state is IEnumerable<KeyValuePair<string, object?>> pares
            ? string.Join(" ", pares.Select(p => $"{p.Key}={p.Value}"))
            : state?.ToString() ?? "";
    }

    [Fact]
    public async Task CA21_LaClaveNoApareceEnLogsNiEnRespuestas()
    {
        const string recibidaMala = "clave-equivocada-c4d8e2";
        var registro = new Registro();
        using var fabrica = _dobles.Fabrica().WithWebHostBuilder(b => b.ConfigureLogging(l =>
        {
            l.ClearProviders();
            l.AddProvider(registro);
            l.SetMinimumLevel(LogLevel.Trace);
            l.AddFilter<Registro>((_, _) => true);
        }));
        var api = fabrica.CreateClient();

        var respuestas = new List<HttpResponseMessage>
        {
            await Enviar(api, "GET", "/api/pedidos", null),
            await Enviar(api, "GET", "/api/pedidos", recibidaMala),
            await Enviar(api, "GET", "/api/pedidos", ApiDePrueba.Clave),
            await Enviar(api, "GET", "/api/pedidos/NO-EXISTE", ApiDePrueba.Clave),
            await Enviar(api, "POST", "/api/pedidos", ApiDePrueba.Clave, "{ esto no es json"),
        };
        // Un error no controlado: en Development, la página de excepción muestra los encabezados recibidos.
        _dobles.FallaElProximoGuardado = true;
        var conExcepcion = await Enviar(api, "POST", "/api/pedidos", ApiDePrueba.Clave, UnPedido);
        Assert.Equal(HttpStatusCode.InternalServerError, conExcepcion.StatusCode);
        respuestas.Add(conExcepcion);

        foreach (var respuesta in respuestas)
        {
            var todo = $"{respuesta.Headers}{respuesta.Content.Headers}{await respuesta.Content.ReadAsStringAsync()}";
            Assert.DoesNotContain(ApiDePrueba.Clave, todo);
            Assert.DoesNotContain(recibidaMala, todo);
        }

        Assert.NotEmpty(registro.Lineas);
        var logs = string.Join("\n", registro.Lineas);
        Assert.DoesNotContain(ApiDePrueba.Clave, logs);
        Assert.DoesNotContain(recibidaMala, logs);
    }
}
