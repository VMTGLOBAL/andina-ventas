using System.Net;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.BaseComun;

/// specs/base-comun.md, CA-27.
public class PruebasErrorNoControlado
{
    const string Detalle = "detalle-interno-que-no-debe-salir";

    static async Task<HttpResponseMessage> PedirAlgoQueFalla(string entorno)
    {
        using var fabrica = new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment(entorno);
            b.UseSetting("AllowedHosts", "*");
            b.UseSetting("Nuevo:Migrar", "false");
            b.UseSetting("Api:Clave", "clave-de-prueba");
            b.UseSetting("Claves:Firma", "firma-de-prueba-no-secreta-de-32-o-mas");
            b.UseSetting("ConnectionStrings:Legado", "Server=127.0.0.1;Port=1;Database=fa_legado");
            b.UseSetting("ConnectionStrings:Nuevo", "Server=127.0.0.1;Port=1;Database=andina_nuevo");
            b.ConfigureTestServices(s => s.AddScoped<IRepositorioClientes>(_ => throw new InvalidOperationException(Detalle)));
        });
        using var cliente = fabrica.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        cliente.DefaultRequestHeaders.Add("X-Api-Key", "clave-de-prueba");
        return await cliente.GetAsync("/api/clientes");
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task CA27_FueraDeDevelopment_RespondeProblemDetailsSinTraza(string entorno)
    {
        var respuesta = await PedirAlgoQueFalla(entorno);
        var cuerpo = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain(Detalle, cuerpo);
        Assert.DoesNotContain(nameof(InvalidOperationException), cuerpo);
        Assert.DoesNotContain("PruebasErrorNoControlado", cuerpo);
    }

    [Fact]
    public async Task CA27_EnDevelopment_MuestraElDetalle()
    {
        var respuesta = await PedirAlgoQueFalla("Development");

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.Contains(Detalle, await respuesta.Content.ReadAsStringAsync());
    }
}