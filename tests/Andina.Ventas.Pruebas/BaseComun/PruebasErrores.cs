using System.Net;
using System.Text;
using Andina.Ventas.Api;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Andina.Ventas.Pruebas.BaseComun;

/// La traducción de errores a HTTP, con rutas de prueba sobre la misma configuración del API.
public class PruebasErrores
{
    sealed record Cuerpo(string Cliente, int Cantidad);

    static async Task<HttpClient> Api()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        builder.Services.AgregarErrores();

        var app = builder.Build();
        app.UsarErrores();
        app.MapGet("/no-existe", () => Resultado<string>.NoExiste("El pedido no existe").AHttp(Results.Ok));
        app.MapGet("/conflicto", () => Resultado<string>.Conflicto("El pedido ya está facturado").AHttp(Results.Ok));
        app.MapGet("/regla", () => Resultado<string>.Falla("El cliente está bloqueado").AHttp(Results.Ok));
        app.MapGet("/bien", () => Resultado<string>.Ok("hecho").AHttp(v => Results.Ok(new { valor = v })));
        app.MapGet("/con-parametro", (int cantidad) => Results.Ok(cantidad));
        app.MapPost("/con-cuerpo", (Cuerpo cuerpo) => Results.Ok(cuerpo));
        await app.StartAsync();
        return app.GetTestClient();
    }

    [Theory]
    [InlineData("/no-existe", HttpStatusCode.NotFound, "El pedido no existe")]
    [InlineData("/conflicto", HttpStatusCode.Conflict, "El pedido ya está facturado")]
    [InlineData("/regla", HttpStatusCode.UnprocessableEntity, "El cliente está bloqueado")]
    public async Task CA26_UnResultadoEnFalla_RespondeSuCodigoConElMensaje(string ruta, HttpStatusCode codigo, string mensaje)
    {
        var respuesta = await (await Api()).GetAsync(ruta);

        Assert.Equal(codigo, respuesta.StatusCode);
        Assert.Equal(mensaje, await Error(respuesta));
    }

    [Fact]
    public async Task CA26_UnResultadoCorrecto_RespondeLoQueDiceElEndpoint()
    {
        var respuesta = await (await Api()).GetAsync("/bien");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("""{"valor":"hecho"}""", await respuesta.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("{ esto no es json", "application/json")]
    [InlineData("", "application/json")]
    [InlineData("""{ "cliente": "3", "cantidad": "tres" }""", "application/json")]
    [InlineData("cliente=3", "text/plain")]
    public async Task CA26_UnCuerpoQueNoSePuedeLeer_Responde400ConError(string cuerpo, string tipo)
    {
        var respuesta = await (await Api()).PostAsync("/con-cuerpo", new StringContent(cuerpo, Encoding.UTF8, tipo));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("La petición está mal formada", await Error(respuesta));
    }

    [Theory]
    [InlineData("/con-parametro")]
    [InlineData("/con-parametro?cantidad=tres")]
    public async Task CA26_UnParametroQueFaltaOEstaMal_Responde400ConError(string ruta)
    {
        var respuesta = await (await Api()).GetAsync(ruta);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("La petición está mal formada", await Error(respuesta));
    }

    [Fact]
    public void CA26_ElApiUsaEsaConfiguracion()
    {
        using var fabrica = new WebApplicationFactory<LegadoContext>()
            .WithWebHostBuilder(b => b.UseSetting("Nuevo:Migrar", "false").UseSetting("Api:Clave", ApiDePrueba.Clave).UseSetting("Claves:Firma", ApiDePrueba.Firma));

        Assert.True(fabrica.Services.GetRequiredService<IOptions<RouteHandlerOptions>>().Value.ThrowOnBadRequest);
    }

    static async Task<string?> Error(HttpResponseMessage respuesta)
    {
        using var json = System.Text.Json.JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("error").GetString();
    }
}
