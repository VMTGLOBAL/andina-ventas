using System.Net;
using System.Text;
using Andina.Ventas.Web.Components;
using Andina.Ventas.Web.Servicios;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pantallas;

/// El adaptador HTTP habla las rutas y las formas de docs/contrato-api.md.
public class PruebasApiVentas
{
    sealed class Servidor(HttpStatusCode codigo, string json) : HttpMessageHandler
    {
        public List<(string Metodo, string Ruta, string? Cuerpo)> Peticiones { get; } = [];
        public List<string?> Claves { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken ct)
        {
            Claves.Add(peticion.Headers.TryGetValues("X-Api-Key", out var valores) ? string.Join(",", valores) : null);
            Peticiones.Add((peticion.Method.Method, peticion.RequestUri!.PathAndQuery,
                peticion.Content is null ? null : await peticion.Content.ReadAsStringAsync(ct)));
            return new HttpResponseMessage(codigo) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    static (ApiVentas Api, Servidor Servidor) Crear(string json, HttpStatusCode codigo = HttpStatusCode.OK)
    {
        var servidor = new Servidor(codigo, json);
        return (new ApiVentas(new HttpClient(servidor) { BaseAddress = new Uri("http://localhost:5280/") }), servidor);
    }

    // CA-18, del lado de quien llama: el HttpClient que arma el front de verdad.
    [Fact]
    public async Task CA18_ElFrontMandaLaClaveDeLaConfiguracion()
    {
        var servidor = new Servidor(HttpStatusCode.OK, "[]");
        using var front = new WebApplicationFactory<App>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Api:Clave", ApiDePrueba.Clave);
            b.UseSetting("Claves:Firma", ApiDePrueba.Firma);
            b.ConfigureTestServices(s =>
                s.ConfigureHttpClientDefaults(c => c.ConfigurePrimaryHttpMessageHandler(() => servidor)));
        });
        using var ambito = front.Services.CreateScope();

        var respuesta = await ambito.ServiceProvider.GetRequiredService<IApiVentas>().ClientesAsync();

        Assert.True(respuesta.Exito);
        Assert.Equal(ApiDePrueba.Clave, Assert.Single(servidor.Claves));
    }

    [Fact]
    public async Task Contrato_ElDetalleDeLaFacturaTraeLineasIvaIncluidoYSumaLineas()
    {
        var (api, servidor) = Crear("""
            { "numero": "001-001-000000005", "pedido": "PED-00004", "nombreCliente": "Ferretería & Pinturas",
              "fecha": "2026-12-12", "total": 67.32, "subtotal": 63.24, "iva": 4.08, "ivaIncluido": true,
              "sumaLineas": 67.32, "estadoPedido": "Facturado",
              "lineas": [ { "producto": "PAP-A4", "descripcion": "Papel", "unidad": "resma", "cantidad": 3,
                            "precio": 10.00, "descuento": 0.05, "importe": 28.50 } ] }
            """);

        var respuesta = await api.FacturaAsync("001-001-000000005");

        var factura = respuesta.Valor!;
        Assert.True(respuesta.Exito);
        Assert.Equal(("GET", "/api/facturas/001-001-000000005"), (servidor.Peticiones[0].Metodo, servidor.Peticiones[0].Ruta));
        Assert.Equal(new DateOnly(2026, 12, 12), factura.Fecha);
        Assert.True(factura.IvaIncluido);
        Assert.Equal(67.32m, factura.SumaLineas);
        Assert.Equal("Facturado", factura.EstadoPedido);
        Assert.Equal(new LineaApi("PAP-A4", "Papel", "resma", 3m, 10.00m, 0.05m, 28.50m), Assert.Single(factura.Lineas));
    }

    [Fact]
    public async Task Contrato_CrearPedidoNoMandaLosCamposOpcionalesVacios()
    {
        var (api, servidor) = Crear(
            """{ "numero": "PED-00004", "estado": "Pendiente", "subtotal": 30.00, "iva": 4.50, "total": 34.50, "avisos": [] }""",
            HttpStatusCode.Created);

        var respuesta = await api.CrearPedidoAsync(new NuevoPedidoApi("3", [new NuevaLineaApi("ACE-001", 3)]));

        Assert.Equal("PED-00004", respuesta.Valor!.Numero);
        Assert.Equal("POST", servidor.Peticiones[0].Metodo);
        Assert.Equal("/api/pedidos", servidor.Peticiones[0].Ruta);
        Assert.Equal("""{"cliente":"3","lineas":[{"producto":"ACE-001","cantidad":3}]}""", servidor.Peticiones[0].Cuerpo);
    }

    [Fact]
    public async Task Contrato_ElErrorDelApiLlegaConSuCodigoYMensaje()
    {
        var (api, servidor) = Crear("""{ "error": "El pedido ya está facturado" }""", HttpStatusCode.Conflict);

        var respuesta = await api.FacturarAsync("PED 1/2");

        Assert.False(respuesta.Exito);
        Assert.Equal(409, respuesta.Codigo);
        Assert.Equal("El pedido ya está facturado", respuesta.Error);
        Assert.Equal("/api/pedidos/PED%201%2F2/factura", servidor.Peticiones[0].Ruta);
    }

    [Fact]
    public async Task Contrato_UnErrorSinCuerpoNoRompeLaPantalla()
    {
        var (api, _) = Crear("", HttpStatusCode.InternalServerError);

        var respuesta = await api.ClientesAsync();

        Assert.False(respuesta.Exito);
        Assert.Equal(500, respuesta.Codigo);
        Assert.False(string.IsNullOrWhiteSpace(respuesta.Error));
    }
}
