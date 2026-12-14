using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.Pedidos;

/// specs/pedidos.md: lo que se rechaza y lo que el vendedor puede indicar.
public class PruebasPedidosRechazos
{
    readonly DoblesVentas _dobles = new();

    async Task<(HttpStatusCode Codigo, JsonElement Cuerpo)> Enviar(string json, string ruta = "/api/pedidos")
    {
        var respuesta = await _dobles.Api().PostAsync(ruta,
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));
        return (respuesta.StatusCode, await respuesta.Content.ReadFromJsonAsync<JsonElement>());
    }

    /// Se rechaza con 422, el mensaje, y sin guardar ni consumir número; calcular responde igual.
    async Task Rechaza(string json, string mensaje)
    {
        foreach (var ruta in (string[])["/api/pedidos", "/api/pedidos/calcular"])
        {
            var (codigo, cuerpo) = await Enviar(json, ruta);

            Assert.Equal(HttpStatusCode.UnprocessableEntity, codigo);
            Assert.Equal(mensaje, cuerpo.GetProperty("error").GetString());
        }

        Assert.Empty(_dobles.Guardados);
        Assert.Equal(0, _dobles.UltimoNumero);
    }

    const string UnaLinea = """[ { "producto": "MOU-INAL", "cantidad": 1 } ]""";

    [Theory]
    [InlineData($$"""{ "lineas": {{UnaLinea}} }""", "Falta el cliente")]
    [InlineData($$"""{ "cliente": "", "lineas": {{UnaLinea}} }""", "Falta el cliente")]
    [InlineData($$"""{ "cliente": "9", "lineas": {{UnaLinea}} }""", "Falta la sucursal")]
    public Task CA13_SinClienteOSinSucursal_SeRechaza(string json, string mensaje) => Rechaza(json, mensaje);

    // La fecha no viaja en la petición (docs/contrato-api.md): la pone el sistema, así que nunca falta.
    [Fact]
    public async Task CA13_LaFechaLaPoneElSistema()
    {
        await Enviar($$"""{ "cliente": "3", "lineas": {{UnaLinea}} }""");

        Assert.Equal(DateOnly.FromDateTime(DateTime.Now), Assert.Single(_dobles.Guardados).Fecha);
    }

    [Theory]
    [InlineData("""{ "cliente": "3" }""")]
    [InlineData("""{ "cliente": "3", "lineas": [] }""")]
    public Task CA14_SinLineas_SeRechaza(string json) => Rechaza(json, "El pedido no tiene líneas");

    [Theory]
    [InlineData("""{ "producto": "MOU-INAL", "cantidad": -1 }""", "La cantidad no es válida")]
    [InlineData("""{ "producto": "MOU-INAL" }""", "La cantidad no es válida")]
    [InlineData("""{ "producto": "MOU-INAL", "cantidad": 1, "descuento": -0.01 }""", "El descuento debe estar entre 0 y 100 %")]
    [InlineData("""{ "producto": "MOU-INAL", "cantidad": 1, "descuento": 1.01 }""", "El descuento debe estar entre 0 y 100 %")]
    public Task CA15_CantidadODescuentoFueraDeRango_SeRechaza(string linea, string mensaje) =>
        Rechaza($$"""{ "cliente": "3", "lineas": [ {{linea}} ] }""", mensaje);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task CA15_LosExtremosDelDescuentoSeAceptan(int descuento)
    {
        var (codigo, _) = await Enviar(
            $$"""{ "cliente": "3", "lineas": [ { "producto": "MOU-INAL", "cantidad": 1, "descuento": {{descuento}} } ] }""");

        Assert.Equal(HttpStatusCode.Created, codigo);
    }

    [Theory]
    [InlineData($$"""{ "cliente": "99", "lineas": {{UnaLinea}} }""", "El cliente no existe")]
    [InlineData("""{ "cliente": "3", "lineas": [ { "producto": "MOU-INAL", "cantidad": 1 }, { "producto": "NADA", "cantidad": 1 } ] }""", "El producto no existe")]
    [InlineData("""{ "cliente": "3", "lineas": [ { "cantidad": 1 } ] }""", "El producto no existe")]
    [InlineData("""{ "cliente": "3", "lineas": [ null ] }""", "El producto no existe")]
    public Task CA16_ClienteOProductoInexistente_SeRechazaYNoCreaNada(string json, string mensaje) =>
        Rechaza(json, mensaje);

    [Fact]
    public Task CA21_ClienteEnEspera_SeRechaza() =>
        Rechaza($$"""{ "cliente": "7", "lineas": {{UnaLinea}} }""", "El cliente está bloqueado");

    [Fact]
    public async Task CA24_ListaMayorista_PrecioDeMon24()
    {
        await Enviar("""{ "cliente": "1", "lineas": [ { "producto": "MON-24", "cantidad": 1 } ] }""");

        Assert.Equal(196.55m, Assert.Single(Assert.Single(_dobles.Guardados).Lineas).Precio);
    }

    [Fact]
    public async Task CA25_PrecioYDescuentoIndicados_SeUsan()
    {
        // Cliente 2: sin indicarlos serían 45,89 × 0,9 = 41,30 y 5 %.
        await Enviar("""
            { "cliente": "2", "lineas": [
              { "producto": "TON-85A", "cantidad": 2, "precio": 40, "descuento": 0.1 },
              { "producto": "TON-85A", "cantidad": 2 } ] }
            """);

        var pedido = Assert.Single(_dobles.Guardados);
        Assert.Equal([(40.00m, 0.1m, 72.00m), (41.30m, 0.05m, 78.47m)],
            pedido.Lineas.Select(l => (l.Precio, l.Descuento, l.Importe)));
        Assert.Equal(150.47m, pedido.SumaLineas);
    }

    [Fact]
    public async Task CA25_PrecioIndicadoEnListaConIva_VaConElIvaDentro()
    {
        await Enviar("""{ "cliente": "3", "lineas": [ { "producto": "MOU-INAL", "cantidad": 1, "precio": 11.50 } ] }""");

        var pedido = Assert.Single(_dobles.Guardados);
        Assert.Equal((10.00m, 1.50m, 11.50m), (pedido.Subtotal, pedido.Iva, pedido.Total));
    }

    [Theory]
    [InlineData("", "10", false, 1.95)]
    [InlineData(""" "sucursal": "11", """, "11", true, 0.00)]
    public async Task CA25_LaSucursalIndicadaMandaEnLaExencion(string sucursal, string guardada, bool exento, double iva)
    {
        await Enviar($$"""{ "cliente": "10", {{sucursal}} "lineas": {{UnaLinea}} }""");

        var pedido = Assert.Single(_dobles.Guardados);
        Assert.Equal((guardada, exento, (decimal)iva), (pedido.Sucursal, pedido.Exento, pedido.Iva));
    }

    [Fact]
    public Task CA25_UnaSucursalQueNoEsDelCliente_SeRechaza() =>
        Rechaza($$"""{ "cliente": "3", "sucursal": "11", "lineas": {{UnaLinea}} }""", "La sucursal no existe");

    static string ConPrecio(string producto) =>
        $$"""{ "cliente": "3", "lineas": [ { "producto": "{{producto}}", "cantidad": 1, "precio": -1 } ] }""";

    [Fact]
    public Task CA37_PrecioNegativoEnUnArticuloDeInventario_SeRechaza() =>
        Rechaza(ConPrecio("MOU-INAL"), "El precio no puede ser menor que 0");

    [Fact]
    public async Task CA37_PrecioNegativoEnUnServicio_SeAceptaSiElLegadoLoPermite()
    {
        var (codigo, _) = await Enviar(ConPrecio("SRV-INST"));

        Assert.Equal(HttpStatusCode.Created, codigo);
        Assert.Equal(-1.00m, Assert.Single(Assert.Single(_dobles.Guardados).Lineas).Precio);
    }

    [Fact]
    public Task CA37_PrecioNegativoEnUnServicio_SeRechazaSiElLegadoNoLoPermite()
    {
        _dobles.Preferencias = new(PreciosNegativos: false, DiasEntrega: 1);

        return Rechaza(ConPrecio("SRV-INST"), "El precio no puede ser menor que 0");
    }

    [Theory]
    [InlineData("", 3)]
    [InlineData(""" "fechaEntrega": "2030-01-15", """, null)]
    public async Task CA38_LaFechaDeEntregaEsLaPedidaOLaDelPedidoMasLosDiasDelLegado(string campo, int? dias)
    {
        _dobles.Preferencias = new(PreciosNegativos: true, DiasEntrega: 3);
        var api = _dobles.Api();

        var creado = await api.PostAsync("/api/pedidos", new StringContent(
            $$"""{ "cliente": "3", {{campo}} "lineas": {{UnaLinea}} }""", System.Text.Encoding.UTF8, "application/json"));
        var numero = (await creado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("numero").GetString();
        var detalle = await api.GetFromJsonAsync<JsonElement>($"/api/pedidos/{numero}");

        var esperada = dias is { } n ? DateOnly.FromDateTime(DateTime.Now).AddDays(n) : new DateOnly(2030, 1, 15);
        Assert.Equal(esperada.ToString("yyyy-MM-dd"), detalle.GetProperty("fechaEntrega").GetString());
    }
}
