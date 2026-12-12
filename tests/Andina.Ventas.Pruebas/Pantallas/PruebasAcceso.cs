using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Andina.Ventas.Web.Components;
using Andina.Ventas.Web.Servicios;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

/// El front completo en memoria: cookie, redirecciones y antifalsificación de verdad; el API, doblado.
public sealed class PruebasAcceso : IDisposable
{
    readonly ApiVentasDoble api = new();
    readonly Reloj reloj = new();
    readonly WebApplicationFactory<App> web;

    public PruebasAcceso() =>
        web = new WebApplicationFactory<App>().WithWebHostBuilder(b => b.ConfigureTestServices(servicios =>
        {
            servicios.AddSingleton<IApiVentas>(api);
            servicios.AddSingleton<TimeProvider>(reloj);
            servicios.AddDataProtection().UseEphemeralDataProtectionProvider();
        }));

    public void Dispose() => web.Dispose();

    HttpClient Navegador() => web.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    static async Task<IHtmlDocument> HtmlAsync(HttpResponseMessage respuesta) =>
        new HtmlParser().ParseDocument(await respuesta.Content.ReadAsStringAsync());

    static string Destino(HttpClient navegador, HttpResponseMessage respuesta)
    {
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        return new Uri(navegador.BaseAddress!, respuesta.Headers.Location!).PathAndQuery;
    }

    static string P(string id) => $"[data-prueba='{id}']";

    /// Envía el formulario como el navegador: con sus campos ocultos.
    static async Task<HttpResponseMessage> EntrarAsync(HttpClient navegador, string ruta = "/entrar", string clave = "secreta")
    {
        var pagina = await HtmlAsync(await navegador.GetAsync(ruta));
        var campos = pagina.QuerySelectorAll("form input[name]")
            .ToDictionary(i => i.GetAttribute("name")!, i => i.GetAttribute("value") ?? "");
        campos["usuario"] = "ana";
        campos["clave"] = clave;
        return await navegador.PostAsync(ruta, new FormUrlEncodedContent(campos));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/clientes")]
    [InlineData("/productos")]
    [InlineData("/pedidos")]
    [InlineData("/pedidos/nuevo")]
    [InlineData("/pedidos/PED-00004")]
    [InlineData("/pedidos/PED-00004/imprimir")]
    [InlineData("/facturas")]
    [InlineData("/facturas/001-001-000000005")]
    [InlineData("/facturas/001-001-000000005/imprimir")]
    public async Task CA10_SinEntrarCualquierPantallaMandaAEntrarYLuegoVuelve(string ruta)
    {
        var navegador = Navegador();

        var entrada = Destino(navegador, await navegador.GetAsync(ruta));
        Assert.Equal($"/entrar?ReturnUrl={Uri.EscapeDataString(ruta)}", entrada);
        Assert.Empty(api.Llamadas);

        Assert.Equal(ruta, Destino(navegador, await EntrarAsync(navegador, entrada)));
    }

    [Theory]
    [InlineData("https://otro.sitio/")]
    [InlineData("//otro.sitio")]
    [InlineData("/\\otro.sitio")]
    public async Task CA10_SoloVuelveAPantallasDelPropioSistema(string fuera)
    {
        var navegador = Navegador();

        var respuesta = await EntrarAsync(navegador, $"/entrar?ReturnUrl={Uri.EscapeDataString(fuera)}");

        Assert.Equal("/", Destino(navegador, respuesta));
    }

    [Fact]
    public async Task CA11_ConLaClaveCorrectaEmiteLaCookieYMuestraElNombre()
    {
        var navegador = Navegador();

        var respuesta = await EntrarAsync(navegador);

        Assert.Equal("/", Destino(navegador, respuesta));
        Assert.Contains(respuesta.Headers.GetValues("Set-Cookie"), c => c.StartsWith("andina.sesion=") && c.Contains("httponly"));
        Assert.Equal([("ana", "secreta")], api.Entradas);
        var inicio = await HtmlAsync(await navegador.GetAsync("/"));
        Assert.Equal("Ana Torres", inicio.QuerySelector(P("usuario-actual"))!.TextContent);
        Assert.NotNull(inicio.QuerySelector(P("salir")));
        Assert.Equal(5, inicio.QuerySelectorAll("nav a").Length);
    }

    [Fact]
    public async Task CA12_ConUn401SeQuedaConElMensajeYSinLaClave()
    {
        api.AlEntrar = (_, _) => new(null, "Usuario o clave incorrectos");
        var navegador = Navegador();

        var respuesta = await EntrarAsync(navegador, clave: "mala");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var pagina = await HtmlAsync(respuesta);
        Assert.Equal("Usuario o clave incorrectos", pagina.QuerySelector(P("error"))!.TextContent);
        Assert.Null(pagina.QuerySelector(P("clave"))!.GetAttribute("value"));
        Assert.DoesNotContain("mala", pagina.DocumentElement.OuterHtml);
        Assert.Equal("ana", pagina.QuerySelector(P("usuario"))!.GetAttribute("value"));
        Assert.StartsWith("/entrar", Destino(navegador, await navegador.GetAsync("/")));
    }

    [Fact]
    public async Task CA13_EscribirLaDireccionSinPermisoNoAbreLaPantalla()
    {
        api.AlEntrar = (_, _) => new(new("ana", "Ana Torres", "Bodega",
            ["inicio", "clientes", "productos", "pedidos"], []), null);
        var navegador = Navegador();
        await EntrarAsync(navegador);

        foreach (var ruta in new[] { "/facturas", "/facturas/001-001-000000005", "/facturas/001-001-000000005/imprimir" })
        {
            var pagina = await HtmlAsync(await navegador.GetAsync(ruta));
            Assert.Contains("No tienes permiso para esta opción", pagina.Body!.TextContent);
            Assert.Null(pagina.QuerySelector(P("menu-facturas")));
        }

        Assert.DoesNotContain(api.Llamadas, l => l.StartsWith("factura"));
    }

    [Fact]
    public async Task CA15_SalirBorraLaCookieYLaDireccionAnteriorYaNoAbre()
    {
        var navegador = Navegador();
        await EntrarAsync(navegador);
        var pagina = await HtmlAsync(await navegador.GetAsync("/pedidos"));
        var formulario = pagina.QuerySelector(P("salir"))!.Closest("form")!;
        Assert.Equal("post", formulario.GetAttribute("method"));
        var campos = formulario.QuerySelectorAll("input[name]")
            .ToDictionary(i => i.GetAttribute("name")!, i => i.GetAttribute("value")!);

        var respuesta = await navegador.PostAsync(formulario.GetAttribute("action"), new FormUrlEncodedContent(campos));

        Assert.Equal("/entrar", Destino(navegador, respuesta));
        Assert.StartsWith("/entrar", Destino(navegador, await navegador.GetAsync("/pedidos")));
    }

    [Fact]
    public async Task CA15_SalirSinTokenNoCierraLaSesion()
    {
        var navegador = Navegador();
        await EntrarAsync(navegador);

        var respuesta = await navegador.PostAsync("/salir", new FormUrlEncodedContent([new("x", "1")]));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await navegador.GetAsync("/pedidos")).StatusCode);
    }

    [Fact]
    public async Task CA16_DiezMinutosSinActividadCierranLaSesion()
    {
        var navegador = Navegador();
        await EntrarAsync(navegador);

        // Cada pantalla pedida vuelve a contar los diez minutos, también antes de la mitad del plazo.
        foreach (var minutos in new[] { 4, 9, 9 })
        {
            reloj.Avanzar(TimeSpan.FromMinutes(minutos));
            Assert.Equal(HttpStatusCode.OK, (await navegador.GetAsync("/pedidos")).StatusCode);
        }

        reloj.Avanzar(TimeSpan.FromMinutes(11));
        Assert.StartsWith("/entrar", Destino(navegador, await navegador.GetAsync("/pedidos")));
    }

    [Fact]
    public async Task CA17_ElFormularioTieneEtiquetasClaveOcultaYToken()
    {
        var navegador = Navegador();

        var pagina = await HtmlAsync(await navegador.GetAsync("/entrar"));

        var controles = pagina.QuerySelectorAll("form input").Where(i => i.GetAttribute("type") != "hidden").ToList();
        Assert.Equal(["usuario", "clave"], controles.Select(i => i.GetAttribute("data-prueba")));
        Assert.All(controles, c => Assert.False(string.IsNullOrWhiteSpace(
            pagina.QuerySelector($"label[for='{c.Id}']")!.TextContent)));
        Assert.Equal("password", controles[1].GetAttribute("type"));
        Assert.NotEmpty(pagina.QuerySelector("input[name='__RequestVerificationToken']")!.GetAttribute("value")!);
        Assert.Equal("Entrar", pagina.QuerySelector(P("entrar"))!.TextContent);
        Assert.Null(pagina.QuerySelector($"nav, {P("lista")}, {P("salir")}"));

        var sinToken = await navegador.PostAsync("/entrar", new FormUrlEncodedContent(
            [new("_handler", "entrar"), new("usuario", "ana"), new("clave", "secreta")]));
        Assert.Equal(HttpStatusCode.BadRequest, sinToken.StatusCode);
        Assert.Empty(api.Entradas);
    }

    sealed class Reloj : TimeProvider
    {
        DateTimeOffset ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
        public void Avanzar(TimeSpan tiempo) => ahora += tiempo;
        public override DateTimeOffset GetUtcNow() => ahora;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
