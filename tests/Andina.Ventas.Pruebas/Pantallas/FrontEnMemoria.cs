using System.Net;
using Andina.Ventas.Web.Components;
using Andina.Ventas.Web.Servicios;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

/// El front completo en memoria, con el doble del API, un reloj que se adelanta y las cookies de un navegador.
sealed class FrontEnMemoria : IDisposable
{
    public static readonly SesionApi Vendedor = new("alumno", "Ana Vendedora", "Ventas (taller)",
        ["inicio", "clientes", "productos", "pedidos", "facturas"], ["entregar", "facturar"]);

    public ApiVentasDoble Api { get; } = new();

    readonly RelojAjustable _reloj = new();
    readonly WebApplicationFactory<App> _fabrica;

    public HttpClient Navegador { get; }

    public FrontEnMemoria(string entorno = "Development", string url = "http://localhost", string? puertoHttps = null)
    {
        _fabrica = new WebApplicationFactory<App>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment(entorno);
            b.UseSetting("AllowedHosts", "*");
            if (puertoHttps is not null) b.UseSetting("https_port", puertoHttps);
            b.ConfigureTestServices(servicios =>
            {
                servicios.AddSingleton<IApiVentas>(Api);
                servicios.AddSingleton<TimeProvider>(_reloj);
            });
        });
        Navegador = _fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri(url),
        });
    }

    public void Pasan(int minutos) => _reloj.Adelanto += TimeSpan.FromMinutes(minutos);

    public static async Task<IHtmlDocument> DocumentoAsync(HttpResponseMessage respuesta) =>
        new HtmlParser().ParseDocument(await respuesta.Content.ReadAsStringAsync());

    /// La ruta a la que redirige, sin importar si la cabecera viene absoluta o relativa.
    public static string Destino(HttpResponseMessage respuesta)
    {
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        return new Uri(new Uri("http://localhost"), respuesta.Headers.Location!).PathAndQuery;
    }

    /// Envía un formulario como el navegador: con sus campos ocultos (token antifalsificación incluido).
    public async Task<HttpResponseMessage> EnviarAsync(string pagina, string selector, string? accion = null,
        params (string Campo, string Valor)[] campos)
    {
        var documento = await DocumentoAsync(await Navegador.GetAsync(pagina));
        var formulario = documento.QuerySelector(selector)!.Closest("form")!;
        var datos = formulario.QuerySelectorAll("input[type=hidden]")
            .ToDictionary(i => i.GetAttribute("name")!, i => i.GetAttribute("value")!);
        foreach (var (campo, valor) in campos) datos[campo] = valor;
        return await Navegador.PostAsync(accion ?? pagina, new FormUrlEncodedContent(datos));
    }

    public Task<HttpResponseMessage> EntrarAsync(string pagina = "/entrar", string clave = "clave-correcta") =>
        EnviarAsync(pagina, "[data-prueba='entrar']", null, ("Datos.Usuario", "alumno"), ("Datos.Clave", clave));

    public async Task EntrarComoAsync(SesionApi sesion)
    {
        Api.Sesion = RespuestaApi<SesionApi>.Ok(sesion);
        var respuesta = await EntrarAsync();
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
    }

    public Task<HttpResponseMessage> SalirAsync(string desde = "/") =>
        EnviarAsync(desde, "[data-prueba='salir']", "/salir");

    public void Dispose()
    {
        Navegador.Dispose();
        _fabrica.Dispose();
    }

    sealed class RelojAjustable : TimeProvider
    {
        public TimeSpan Adelanto { get; set; }
        public override DateTimeOffset GetUtcNow() => System.GetUtcNow() + Adelanto;
    }
}
