using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.Pedidos;

/// specs/pedidos.md, CA-39 a CA-44: lo que se rechaza o se ignora cuando se llama al API directamente.
public class PruebasPedidosReglasApi
{
    readonly DoblesVentas _dobles = new();
    HttpClient? _api;
    HttpClient Api => _api ??= _dobles.Api();

    static readonly string[] CrearYCalcular = ["/api/pedidos", "/api/pedidos/calcular"];

    async Task<(HttpStatusCode Codigo, JsonElement Cuerpo)> Enviar(string json, string ruta = "/api/pedidos")
    {
        var respuesta = await Api.PostAsync(ruta, new StringContent(json, Encoding.UTF8, "application/json"));
        return (respuesta.StatusCode, await respuesta.Content.ReadFromJsonAsync<JsonElement>());
    }

    /// Se rechaza igual al crear y al calcular, sin guardar ni consumir número.
    async Task Rechaza(string json, HttpStatusCode esperado, string mensaje)
    {
        foreach (var ruta in CrearYCalcular)
        {
            var (codigo, cuerpo) = await Enviar(json, ruta);

            Assert.True(codigo == esperado, $"{ruta}: {(int)codigo} {cuerpo}");
            Assert.Equal(mensaje, cuerpo.GetProperty("error").GetString());
        }

        Assert.Empty(_dobles.Guardados);
        Assert.Equal(0, _dobles.UltimoNumero);
    }

    static string UnaLinea(string campos) => $$"""{ "cliente": "3", "lineas": [ { "producto": "MOU-INAL"{{campos}} } ] }""";

    static string JuntoAUnaValida(string linea) =>
        $$"""{ "cliente": "3", "lineas": [ { "producto": "MON-24", "cantidad": 1 }, {{linea}} ] }""";

    const string MensajeCantidad = "La cantidad debe ser mayor que 0 y no pasar de 1000";

    [Theory]
    [InlineData("")]
    [InlineData(""", "cantidad": null""")]
    [InlineData(""", "cantidad": -3""")]
    [InlineData(""", "cantidad": 0""")]
    [InlineData(""", "cantidad": 0.00004""")]
    public async Task CA39_SinCantidadOConCeroOMenos_Responde400(string campo)
    {
        await Rechaza(UnaLinea(campo), HttpStatusCode.BadRequest, MensajeCantidad);
        await Rechaza(JuntoAUnaValida($$"""{ "producto": "MOU-INAL"{{campo}} }"""), HttpStatusCode.BadRequest, MensajeCantidad);
    }

    [Theory]
    [InlineData("""{ "cliente": "99", "lineas": [ { "producto": "MOU-INAL", "cantidad": 0 } ] }""")]
    [InlineData("""{ "cliente": "7", "lineas": [ { "producto": "MOU-INAL", "cantidad": 0 } ] }""")]
    [InlineData("""{ "cliente": "3", "lineas": [ { "producto": "NO-EXISTE", "cantidad": -3 } ] }""")]
    public Task CA39_LaCantidadSeValidaAntesQueClienteYProductos(string json) =>
        Rechaza(json, HttpStatusCode.BadRequest, MensajeCantidad);

    [Fact]
    public async Task CA39_MedioSeAcepta()
    {
        var (codigo, _) = await Enviar(UnaLinea(""", "cantidad": 0.5"""));

        Assert.Equal(HttpStatusCode.Created, codigo);
        Assert.Equal(0.5m, Assert.Single(Assert.Single(_dobles.Guardados).Lineas).Cantidad);
    }

    [Theory]
    [InlineData("1000.00001")]
    [InlineData("1000.01")]
    [InlineData("1001")]
    public async Task CA40_MasDeMil_Responde400(string cantidad)
    {
        await Rechaza(UnaLinea($$""", "cantidad": {{cantidad}}"""), HttpStatusCode.BadRequest, MensajeCantidad);
        await Rechaza(JuntoAUnaValida($$"""{ "producto": "MOU-INAL", "cantidad": {{cantidad}} }"""),
            HttpStatusCode.BadRequest, MensajeCantidad);
    }

    [Fact]
    public async Task CA40_MilSeAcepta()
    {
        var (codigo, _) = await Enviar(UnaLinea(""", "cantidad": 1000"""));

        Assert.Equal(HttpStatusCode.Created, codigo);
    }

    [Theory]
    [InlineData("""{ "cliente": "3", "lineas": [ { "producto": "NO-EXISTE", "cantidad": 1 } ] }""")]
    [InlineData("""{ "cliente": "3", "lineas": [ { "producto": "MON-24", "cantidad": 1 }, { "producto": "NO-EXISTE", "cantidad": 1 } ] }""")]
    public Task CA41_ProductoQueNoExiste_Responde422(string json) =>
        Rechaza(json, HttpStatusCode.UnprocessableEntity, "El producto no existe");

    [Theory]
    [InlineData(""", "precio": 0""")]
    [InlineData(""", "precio": 0.01""")]
    [InlineData(""", "precio": -5""")]
    [InlineData(""", "precio": 999999""")]
    [InlineData(""", "descuento": 1""")]
    [InlineData(""", "descuento": -5""")]
    [InlineData(""", "descuento": 999999""")]
    [InlineData(""", "precio": 0, "descuento": 1""")]
    [InlineData(""", "subtotal": 0, "iva": 0, "total": 0""")]
    public async Task CA42_PrecioYDescuentoDeLaLinea_SeIgnoran(string campos)
    {
        var json = $$"""{ "cliente": "3", "lineas": [ { "producto": "LAP-14", "cantidad": 2{{campos}} } ] }""";

        var (codigoCalculo, calculo) = await Enviar(json, "/api/pedidos/calcular");
        var (codigoPedido, _) = await Enviar(json);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Created), (codigoCalculo, codigoPedido));
        Assert.Equal(1955.00m, calculo.GetProperty("total").GetDecimal());
        var pedido = Assert.Single(_dobles.Guardados);
        var linea = Assert.Single(pedido.Lineas);
        Assert.Equal((977.50m, 0m, 1955.00m, 1955.00m), (linea.Precio, linea.Descuento, linea.Importe, pedido.Total));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1")]
    [InlineData("999999")]
    public async Task CA42_MontosDelDocumento_SeIgnoran(string valor)
    {
        var json = $$"""
            { "cliente": "3", "subtotal": {{valor}}, "iva": {{valor}}, "total": {{valor}},
              "lineas": [ { "producto": "LAP-14", "cantidad": 2 } ] }
            """;

        var (codigo, cuerpo) = await Enviar(json);

        Assert.Equal(HttpStatusCode.Created, codigo);
        Assert.Equal((1700.00m, 255.00m, 1955.00m),
            (cuerpo.GetProperty("subtotal").GetDecimal(), cuerpo.GetProperty("iva").GetDecimal(),
                cuerpo.GetProperty("total").GetDecimal()));
    }

    [Fact]
    public async Task CA42_ElDescuentoEsElDelCliente()
    {
        await Enviar("""{ "cliente": "2", "lineas": [ { "producto": "TON-85A", "cantidad": 2, "precio": 40, "descuento": 0.1 } ] }""");

        var linea = Assert.Single(Assert.Single(_dobles.Guardados).Lineas);
        Assert.Equal((41.30m, 0.05m, 78.47m), (linea.Precio, linea.Descuento, linea.Importe));
    }

    async Task<Pedido> CrearPedido()
    {
        var (codigo, _) = await Enviar(UnaLinea(""", "cantidad": 2"""));
        Assert.Equal(HttpStatusCode.Created, codigo);
        return _dobles.Guardados[^1];
    }

    void BloquearCliente(bool bloqueado = true)
    {
        var i = _dobles.Clientes.FindIndex(c => c.Codigo == "3");
        _dobles.Clientes[i] = _dobles.Clientes[i] with { Bloqueado = bloqueado };
    }

    Task<HttpResponseMessage> Facturar(Pedido pedido) => Api.PostAsync($"/api/pedidos/{pedido.Numero}/factura", null);

    static async Task Es422(HttpResponseMessage respuesta, string mensaje)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
        Assert.Equal(mensaje, (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task CA43_ClienteBloqueadoDespuesDeCrearElPedido_NoSeFactura()
    {
        var pedido = await CrearPedido();
        BloquearCliente();

        await Es422(await Facturar(pedido), "El cliente está bloqueado");

        Assert.Empty(_dobles.Facturas);
        Assert.Empty(_dobles.Entregas);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
        // Ningún número se consumió: al desbloquearlo salen los primeros.
        BloquearCliente(false);
        Assert.Equal(HttpStatusCode.Created, (await Facturar(pedido)).StatusCode);
        Assert.Equal(("NE-000003", "001-001-000000005"),
            (Assert.Single(_dobles.Entregas).Numero, Assert.Single(_dobles.Facturas).Numero));
    }

    [Fact]
    public async Task CA43_PedidoYaEntregadoYClienteBloqueado_NoSeFactura()
    {
        var pedido = await CrearPedido();
        Assert.Equal(HttpStatusCode.Created, (await Api.PostAsync($"/api/pedidos/{pedido.Numero}/entrega", null)).StatusCode);
        BloquearCliente();

        await Es422(await Facturar(pedido), "El cliente está bloqueado");

        Assert.Empty(_dobles.Facturas);
        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
    }

    [Fact]
    public async Task CA43_ClienteQueYaNoEstaActivo_NoSeFactura()
    {
        var pedido = await CrearPedido();
        _dobles.Clientes.RemoveAll(c => c.Codigo == "3");

        await Es422(await Facturar(pedido), "El cliente no existe");

        Assert.Empty(_dobles.Facturas);
        Assert.Empty(_dobles.Entregas);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
    }

    // 0,0001 × 14,94 = 0,0015: la cantidad es válida, pero el importe redondea a 0,00.
    [Fact]
    public Task CA44_TotalCero_Responde422() =>
        Rechaza(UnaLinea(""", "cantidad": 0.0001"""), HttpStatusCode.UnprocessableEntity, "El total debe ser mayor que 0");

    [Fact]
    public Task CA44_TotalNegativo_Responde422()
    {
        var i = _dobles.Productos.FindIndex(p => p.Codigo == "SRV-INST");
        _dobles.Productos[i] = new Producto("SRV-INST", "Instalación", "hr", 0.15m, [new PrecioProducto(1, -1m)], false);

        return Rechaza("""{ "cliente": "3", "lineas": [ { "producto": "SRV-INST", "cantidad": 1 } ] }""",
            HttpStatusCode.UnprocessableEntity, "El total debe ser mayor que 0");
    }
}
