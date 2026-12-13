using System.Net;
using System.Text;
using Andina.Ventas.Web.Servicios;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasAdaptador
{
    static (IApiVentas Api, List<string> Peticiones) Crear(Func<string, (HttpStatusCode, string)> responder)
    {
        var servidor = new Servidor(responder);
        return (new ApiVentas(new HttpClient(servidor) { BaseAddress = new Uri("http://localhost:5280") }),
            servidor.Peticiones);
    }

    [Fact]
    public async Task CAP08_ElAdaptadorEnviaElPedidoYLeeElMensajeDeError()
    {
        var (api, peticiones) = Crear(peticion => peticion.StartsWith("POST /api/pedidos/calcular")
            ? (HttpStatusCode.OK, """{"lineas":[{"producto":"ACE-001","descripcion":"Aceite","cantidad":3,"precio":10.00,"importe":30.00}],"subtotal":30.00,"iva":4.50,"total":34.50}""")
            : (HttpStatusCode.UnprocessableEntity, """{"error":"El cliente está bloqueado"}"""));
        var pedido = new PeticionPedido("3", [new("ACE-001", 3)]);

        var calculo = await api.CalcularPedidoAsync(pedido);
        var creado = await api.CrearPedidoAsync(pedido);

        Assert.Equal(34.50m, calculo.Valor!.Total);
        Assert.Equal(30.00m, Assert.Single(calculo.Valor.Lineas).Importe);
        Assert.Null(creado.Valor);
        Assert.Equal("El cliente está bloqueado", creado.Error);
        Assert.False(creado.Conflicto);
        const string cuerpo = """{"cliente":"3","lineas":[{"producto":"ACE-001","cantidad":3}]}""";
        Assert.Equal([$"POST /api/pedidos/calcular {cuerpo}", $"POST /api/pedidos {cuerpo}"], peticiones);
    }

    [Fact]
    public async Task CAP10_ElAdaptadorUsaLasRutasDeFacturarEntregarYDetalle()
    {
        var (api, peticiones) = Crear(peticion => peticion.StartsWith("POST")
            ? (HttpStatusCode.Conflict, """{"error":"El pedido ya está facturado"}""")
            : (HttpStatusCode.NotFound, """{"error":"No existe"}"""));

        var factura = await api.FacturarAsync("PED 4");
        await api.EntregarAsync("PED 4");

        Assert.True(factura.Conflicto);
        Assert.Equal("El pedido ya está facturado", factura.Error);
        Assert.Null(await api.PedidoAsync("PED 4"));
        Assert.Null(await api.FacturaAsync("001/1"));
        Assert.Equal(
            [
                "POST /api/pedidos/PED%204/factura ", "POST /api/pedidos/PED%204/entrega ",
                "GET /api/pedidos/PED%204 ", "GET /api/facturas/001%2F1 ",
            ],
            peticiones);
    }

    [Fact]
    public async Task CAP08_SinRespuestaDelApiDevuelveUnMensaje()
    {
        var (api, _) = Crear(_ => throw new HttpRequestException("apagado"));

        var creado = await api.CrearPedidoAsync(new("3", []));

        Assert.Equal("No se pudo contactar el API", creado.Error);
    }

    [Fact]
    public async Task CA11_ElAdaptadorEntraPorPostApiSesion()
    {
        var (api, peticiones) = Crear(_ => (HttpStatusCode.OK,
            """{"usuario":"ana","nombre":"Ana Torres","rol":"Ventas","menu":["inicio"],"acciones":["facturar"]}"""));

        var sesion = (await api.EntrarAsync("ana", "secreta")).Valor!;

        Assert.Equal("Ana Torres", sesion.Nombre);
        Assert.Equal(["inicio"], sesion.Menu);
        Assert.Equal(["facturar"], sesion.Acciones);
        Assert.Equal(["""POST /api/sesion {"usuario":"ana","clave":"secreta"}"""], peticiones);
    }

    sealed class Servidor(Func<string, (HttpStatusCode Estado, string Json)> responder) : HttpMessageHandler
    {
        public List<string> Peticiones { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken ct)
        {
            var cuerpo = peticion.Content is null ? "" : await peticion.Content.ReadAsStringAsync(ct);
            var linea = $"{peticion.Method} {peticion.RequestUri!.PathAndQuery} {cuerpo}";
            Peticiones.Add(linea);
            var (estado, json) = responder(linea);
            return new HttpResponseMessage(estado) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
