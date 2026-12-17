using System.Net;
using Andina.Ventas.Dominio;
using Andina.Ventas.Pruebas.Pantallas;
using Andina.Ventas.Pruebas.Pedidos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Acceso;

/// specs/acceso.md, CA-26: HTTPS y la cookie de sesión, en el API y en la Web.
public class PruebasHttps
{
    const string Hsts = "Strict-Transport-Security";

    sealed class BasesBien : IComprobadorBases
    {
        public Task<EstadoBases> ComprobarAsync(CancellationToken ct = default) => Task.FromResult(new EstadoBases(true, true));
    }

    static async Task<HttpResponseMessage> AlApi(string entorno, string url)
    {
        using var fabrica = new DoblesVentas().Fabrica().WithWebHostBuilder(b =>
        {
            b.UseEnvironment(entorno);
            b.UseSetting("https_port", "443");
            b.UseSetting("AllowedHosts", "*");
            b.ConfigureTestServices(s => s.AddSingleton<IComprobadorBases, BasesBien>());
        });
        var direccion = new Uri(url);
        using var cliente = fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri(direccion.GetLeftPart(UriPartial.Authority)),
        });
        return await cliente.GetAsync(direccion.PathAndQuery);
    }

    [Theory]
    [InlineData("/api/clientes")]
    [InlineData("/api/salud")]
    public async Task CA26_ApiFueraDeDevelopment_PorHttpRedirigeAntesDeMirarLaClave(string ruta)
    {
        var respuesta = await AlApi("Production", "http://andina.example" + ruta);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, respuesta.StatusCode);
        Assert.Equal("https://andina.example" + ruta, respuesta.Headers.Location?.ToString());
    }

    [Fact]
    public async Task CA26_ApiFueraDeDevelopment_PorHttpsEnviaHsts()
    {
        var respuesta = await AlApi("Production", "https://andina.example/api/salud");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True(respuesta.Headers.Contains(Hsts));
    }

    [Theory]
    [InlineData("http://andina.example/api/salud")]
    [InlineData("https://andina.example/api/salud")]
    public async Task CA26_ApiEnDevelopment_NiRedirigeNiEnviaHsts(string url)
    {
        var respuesta = await AlApi("Development", url);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.False(respuesta.Headers.Contains(Hsts));
    }

    [Fact]
    public async Task CA26_WebFueraDeDevelopment_PorHttpRedirige()
    {
        using var front = new FrontEnMemoria("Production", "http://andina.example", puertoHttps: "443");

        var respuesta = await front.Navegador.GetAsync("/entrar");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, respuesta.StatusCode);
        Assert.Equal("https://andina.example/entrar", respuesta.Headers.Location?.ToString());
    }

    [Fact]
    public async Task CA26_WebFueraDeDevelopment_PorHttpsEnviaHsts()
    {
        using var front = new FrontEnMemoria("Production", "https://andina.example", puertoHttps: "443");

        var respuesta = await front.Navegador.GetAsync("/entrar");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True(respuesta.Headers.Contains(Hsts));
    }

    static async Task<string> CookieAlEntrar(FrontEnMemoria front)
    {
        front.Api.Sesion = Web.Servicios.RespuestaApi<Web.Servicios.SesionApi>.Ok(FrontEnMemoria.Vendedor);
        var respuesta = await front.EntrarAsync();
        return Assert.Single(respuesta.Headers.GetValues("Set-Cookie"), c => c.StartsWith("Andina.Sesion=")).ToLowerInvariant();
    }

    // Sin puerto HTTPS no hay redirección: así se ve que Secure no depende de cómo llegó la petición
    // (detrás de un proxy que termina TLS, llega por http).
    [Theory]
    [InlineData("http://andina.example", null)]
    [InlineData("https://andina.example", "443")]
    public async Task CA26_WebFueraDeDevelopment_LaCookieEsSecureHttpOnlyYLax(string url, string? puertoHttps)
    {
        using var front = new FrontEnMemoria("Production", url, puertoHttps);

        var cookie = await CookieAlEntrar(front);

        Assert.Contains("; secure", cookie);
        Assert.Contains("; httponly", cookie);
        Assert.Contains("; samesite=lax", cookie);
    }

    [Fact]
    public async Task CA26_WebEnDevelopment_SeEntraPorHttpLocalhostConLaCookieSinSecure()
    {
        using var front = new FrontEnMemoria("Development", "http://localhost", puertoHttps: "443");

        var cookie = await CookieAlEntrar(front);

        Assert.DoesNotContain("; secure", cookie);
        Assert.Contains("; httponly", cookie);
        Assert.Contains("; samesite=lax", cookie);
        Assert.Equal(HttpStatusCode.OK, (await front.Navegador.GetAsync("/")).StatusCode);
    }
}
