using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Andina.Ventas.Pruebas.Pedidos;

/// specs/pedidos.md: calcular, consultar y la numeración cuando el guardado falla.
public class PruebasPedidosConsultas
{
    readonly DoblesVentas _dobles = new();
    HttpClient? _api;
    HttpClient Api => _api ??= _dobles.Api();

    static object Pedido(string cliente, params (string Producto, decimal Cantidad)[] lineas) =>
        new { cliente, lineas = lineas.Select(l => new { producto = l.Producto, cantidad = l.Cantidad }) };

    async Task<JsonElement> Enviar(object pedido, string ruta = "/api/pedidos")
    {
        var respuesta = await Api.PostAsJsonAsync(ruta, pedido);
        Assert.True(respuesta.IsSuccessStatusCode, $"{respuesta.StatusCode}");
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    static string Hoy => DateTime.Now.ToString("yyyy-MM-dd");

    [Fact]
    public async Task CA33_Calcular_DevuelveLineasYMontosSinGuardarNiConsumirNumero()
    {
        var respuesta = await Api.PostAsJsonAsync("/api/pedidos/calcular", Pedido("2", ("PAP-A4", 60), ("TEC-USB", 15)));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(
            """{"lineas":[{"producto":"PAP-A4","descripcion":"Descripción de PAP-A4","unidad":"resma","cantidad":60,"precio":4.91,"descuento":0.05,"importe":279.87},{"producto":"TEC-USB","descripcion":"Descripción de TEC-USB","unidad":"und","cantidad":15,"precio":15.01,"descuento":0.05,"importe":213.89}],"subtotal":493.76,"iva":74.06,"total":567.82}""",
            JsonSerializer.Serialize(await respuesta.Content.ReadFromJsonAsync<JsonElement>(),
                new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Assert.Empty(_dobles.Guardados);
        Assert.Equal(0, _dobles.UltimoNumero);
    }

    [Theory]
    [InlineData("2", "TON-85A", 20)]
    [InlineData("8", "MOU-INAL", 3)]
    [InlineData("4", "MON-24", 2)]
    public async Task CA33_Calcular_DaLosMismosMontosQueCrear(string cliente, string producto, int cantidad)
    {
        var calculado = await Enviar(Pedido(cliente, (producto, cantidad)), "/api/pedidos/calcular");
        var creado = await Enviar(Pedido(cliente, (producto, cantidad)));

        foreach (var monto in (string[])["subtotal", "iva", "total"])
            Assert.Equal(creado.GetProperty(monto).GetDecimal(), calculado.GetProperty(monto).GetDecimal());
    }

    [Fact]
    public async Task CA34_LaListaSaleDelMasNuevoAlMasViejo()
    {
        await Enviar(Pedido("3", ("MOU-INAL", 1)));
        await Enviar(Pedido("8", ("MOU-INAL", 2)));

        var lista = await Api.GetFromJsonAsync<JsonElement>("/api/pedidos");

        Assert.Equal(2, lista.GetArrayLength());
        Assert.Equal(["numero", "cliente", "nombreCliente", "fecha", "estado", "total"],
            lista[0].EnumerateObject().Select(p => p.Name));
        Assert.Equal(("PED-00005", "8", "María José Ñaupari", Hoy, "Pendiente", 29.88m),
            (lista[0].GetProperty("numero").GetString(), lista[0].GetProperty("cliente").GetString(),
                lista[0].GetProperty("nombreCliente").GetString(), lista[0].GetProperty("fecha").GetString(),
                lista[0].GetProperty("estado").GetString(), lista[0].GetProperty("total").GetDecimal()));
        Assert.Equal("PED-00004", lista[1].GetProperty("numero").GetString());
    }

    [Fact]
    public async Task CA34_ElDetalleAgregaLineasYMontos()
    {
        await Enviar(Pedido("3", ("MON-24", 1)));

        var detalle = await Api.GetFromJsonAsync<JsonElement>("/api/pedidos/PED-00004");

        Assert.Equal(
            ["numero", "cliente", "nombreCliente", "fecha", "estado", "total", "lineas", "subtotal", "iva",
                "ivaIncluido", "sumaLineas", "version", "fechaEntrega"],
            detalle.EnumerateObject().Select(p => p.Name));
        Assert.Equal((218.39m, 189.90m, 28.49m, true, 218.39m, 0),
            (detalle.GetProperty("total").GetDecimal(), detalle.GetProperty("subtotal").GetDecimal(),
                detalle.GetProperty("iva").GetDecimal(), detalle.GetProperty("ivaIncluido").GetBoolean(),
                detalle.GetProperty("sumaLineas").GetDecimal(), detalle.GetProperty("version").GetInt32()));
        var linea = Assert.Single(detalle.GetProperty("lineas").EnumerateArray());
        Assert.Equal(["producto", "descripcion", "unidad", "cantidad", "precio", "descuento", "importe"],
            linea.EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task CA34_UnNumeroQueNoExiste_Responde404()
    {
        var respuesta = await Api.GetAsync("/api/pedidos/PED-99999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("El pedido no existe",
            (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task CA35_ElPedidoNoCambiaAunqueCambienLosMaestros()
    {
        await Enviar(Pedido("2", ("PAP-A4", 60)));
        var antes = await Api.GetStringAsync("/api/pedidos/PED-00004");

        var i = _dobles.Clientes.FindIndex(c => c.Codigo == "2");
        _dobles.Clientes[i] = _dobles.Clientes[i] with
        {
            Nombre = "Otro nombre",
            Descuento = 0.5m,
            Sucursales = [new Sucursal("2", "Matriz", Exenta: true)],
        };
        var p = _dobles.Productos.FindIndex(x => x.Codigo == "PAP-A4");
        _dobles.Productos[p] = new Producto("PAP-A4", "Otra descripción", "caja", 0m, [new PrecioProducto(1, 99m)]);

        Assert.Equal(antes, await Api.GetStringAsync("/api/pedidos/PED-00004"));
        var guardado = Assert.Single(_dobles.Guardados);
        Assert.False(guardado.Exento);
        Assert.Equal(("resma", 4.91m, 0.05m),
            (guardado.Lineas[0].Unidad, guardado.Lineas[0].Precio, guardado.Lineas[0].Descuento));
    }

    [Fact]
    public async Task CA36_SiElGuardadoFalla_ElSiguienteRecibeElNumeroQueNoSeUso()
    {
        _dobles.FallaElProximoGuardado = true;

        var fallido = await Api.PostAsJsonAsync("/api/pedidos", Pedido("3", ("MOU-INAL", 1)));
        var siguiente = await Enviar(Pedido("3", ("MOU-INAL", 1)));

        Assert.Equal(HttpStatusCode.InternalServerError, fallido.StatusCode);
        Assert.Equal("PED-00004", siguiente.GetProperty("numero").GetString());
    }

    // El contador real no guarda por su cuenta: se confirma en el mismo SaveChanges que el pedido.
    [Fact]
    public async Task CA36_ElNumeroYElPedidoSeConfirmanJuntos()
    {
        await Enviar(Pedido("3", ("MOU-INAL", 1)));
        var espia = new EspiaDeGuardado();
        await using var nuevo = new NuevoContext(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", new MySqlServerVersion(new Version(8, 0, 36)))
            .AddInterceptors(espia)
            .Options);
        nuevo.Attach(new Numeracion { Tipo = TipoDocumento.Pedido, Ultimo = 3 });

        await new ContadorDocumentos(nuevo).AnotarAsync(TipoDocumento.Pedido, 4);
        Assert.Empty(espia.Guardados);
        await new RepositorioPedidos(nuevo).GuardarAsync(_dobles.Guardados[0]);

        Assert.Equal(["numeracion Modified", "pedido Added", "pedido_linea Added"], Assert.Single(espia.Guardados));
    }

    sealed class EspiaDeGuardado : SaveChangesInterceptor
    {
        public List<string[]> Guardados { get; } = [];

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Guardados.Add([.. eventData.Context!.ChangeTracker.Entries()
                .Select(e => $"{e.Metadata.GetTableName()} {e.State}")
                .Order()]);
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
        }
    }
}
