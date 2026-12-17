using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Andina.Ventas.Pruebas.Pedidos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Andina.Ventas.Pruebas.Entregas;

/// specs/entregas.md: entregar un pedido completo.
public class PruebasEntregas
{
    readonly DoblesVentas _dobles = new();
    HttpClient? _api;
    HttpClient Api => _api ??= _dobles.Api();

    async Task<Pedido> CrearPedido(string cliente, params (string Producto, decimal Cantidad)[] lineas)
    {
        var respuesta = await Api.PostAsJsonAsync("/api/pedidos",
            new { cliente, lineas = lineas.Select(l => new { producto = l.Producto, cantidad = l.Cantidad }) });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return _dobles.Guardados[^1];
    }

    Task<HttpResponseMessage> Entregar(string numero) => Api.PostAsync($"/api/pedidos/{numero}/entrega", null);

    static async Task<string?> Error(HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString();

    [Fact]
    public async Task CA01_EntregarUnPedidoPendiente_GuardaLaEntregaCompleta()
    {
        var pedido = await CrearPedido("2", ("TON-85A", 20), ("PAP-A4", 60));

        var respuesta = await Entregar(pedido.Numero);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal("""{"numero":"NE-000003","pedido":"PED-00004","estadoPedido":"Entregado"}""",
            await respuesta.Content.ReadAsStringAsync());
        var entrega = Assert.Single(_dobles.Entregas);
        Assert.Equal(("PED-00004", DateOnly.FromDateTime(DateTime.Now)), (entrega.Pedido, entrega.Fecha));
        Assert.Equal(pedido.Lineas, entrega.Lineas);
        // Cada documento tiene sus propias líneas.
        Assert.All(entrega.Lineas, l => Assert.DoesNotContain(pedido.Lineas, otra => ReferenceEquals(l, otra)));
        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
        var detalle = await Api.GetFromJsonAsync<JsonElement>($"/api/pedidos/{pedido.Numero}");
        Assert.Equal("Entregado", detalle.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task CA02_ElNumeroSigueAlUltimoDeLosDosSistemas()
    {
        var primero = await CrearPedido("3", ("MOU-INAL", 1));
        var segundo = await CrearPedido("3", ("MOU-INAL", 1));

        await Entregar(primero.Numero);
        await Entregar(segundo.Numero);

        Assert.Equal(["NE-000003", "NE-000004"], _dobles.Entregas.Select(e => e.Numero));
    }

    [Theory]
    [InlineData("2", "TON-85A:20,PAP-A4:60,TEC-USB:15", 1278.46, 191.77, 1470.23)]
    [InlineData("1", "LAP-14:2,MON-24:2,CAB-HDMI:4", 2180.76, 327.11, 2507.87)]
    [InlineData("8", "LIB-CONT:2,PAP-A4:3,MOU-INAL:1", 63.24, 4.08, 67.32)]
    public async Task CA03_LosMontosSonLosDelPedido(string cliente, string lineas, double subtotal, double iva, double total)
    {
        var pedido = await CrearPedido(cliente,
            [.. lineas.Split(',').Select(l => l.Split(':')).Select(l => (l[0], decimal.Parse(l[1])))]);

        await Entregar(pedido.Numero);

        var entrega = Assert.Single(_dobles.Entregas);
        Assert.Equal(((decimal)subtotal, (decimal)iva, (decimal)total), (entrega.Subtotal, entrega.Iva, entrega.Total));
        Assert.Equal((pedido.IvaIncluido, pedido.SumaLineas), (entrega.IvaIncluido, entrega.SumaLineas));
    }

    [Fact]
    public async Task CA04_EntregarDosVeces_Responde409YNoCreaNada()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1));
        await Entregar(pedido.Numero);

        var respuesta = await Entregar(pedido.Numero);
        var otro = await CrearPedido("3", ("MOU-INAL", 1));
        await Entregar(otro.Numero);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("El pedido ya está entregado", await Error(respuesta));
        // El rechazo no consumió número.
        Assert.Equal(["NE-000003", "NE-000004"], _dobles.Entregas.Select(e => e.Numero));
    }

    [Fact]
    public async Task CA04_UnPedidoFacturado_Responde409()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1));
        pedido.Estado = EstadoPedido.Facturado;

        var respuesta = await Entregar(pedido.Numero);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("El pedido ya está entregado", await Error(respuesta));
        Assert.Empty(_dobles.Entregas);
    }

    [Fact]
    public async Task CA05_UnPedidoQueNoExiste_Responde404()
    {
        var respuesta = await Entregar("PED-99999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("El pedido no existe", await Error(respuesta));
        Assert.Empty(_dobles.Entregas);
    }

    [Fact]
    public async Task CA07_LaEntregaQueCreaLaFactura_EsIgualYLlevaNumero()
    {
        var entregado = await CrearPedido("2", ("TON-85A", 20), ("PAP-A4", 60));
        var facturado = await CrearPedido("2", ("TON-85A", 20), ("PAP-A4", 60));

        await Entregar(entregado.Numero);
        var respuesta = await Api.PostAsync($"/api/pedidos/{facturado.Numero}/factura", null);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var (porEntrega, porFactura) = (_dobles.Entregas[0], _dobles.Entregas[1]);
        Assert.Equal(("NE-000003", "NE-000004"), (porEntrega.Numero, porFactura.Numero));
        Assert.Equal((facturado.Numero, porEntrega.Fecha, porEntrega.IvaIncluido), (porFactura.Pedido, porFactura.Fecha, porFactura.IvaIncluido));
        Assert.Equal((porEntrega.SumaLineas, porEntrega.Subtotal, porEntrega.Iva, porEntrega.Total),
            (porFactura.SumaLineas, porFactura.Subtotal, porFactura.Iva, porFactura.Total));
        Assert.Equal(porEntrega.Lineas, porFactura.Lineas);
    }

    [Theory]
    [InlineData(true, "El cliente está bloqueado")]
    [InlineData(false, "El cliente no existe")]
    public async Task CA08_ClienteBloqueadoOInactivoAlEntregar_Responde422YNoCreaNada(bool sigueActivo, string mensaje)
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1));
        var i = _dobles.Clientes.FindIndex(c => c.Codigo == "3");
        var cliente = _dobles.Clientes[i];
        if (sigueActivo) _dobles.Clientes[i] = cliente with { Bloqueado = true };
        else _dobles.Clientes.RemoveAt(i);

        var respuesta = await Entregar(pedido.Numero);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
        Assert.Equal(mensaje, await Error(respuesta));
        Assert.Empty(_dobles.Entregas);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
        // No se consumió número: con el cliente en regla, la entrega es la primera.
        if (sigueActivo) _dobles.Clientes[i] = cliente;
        else _dobles.Clientes.Insert(i, cliente);
        Assert.Equal(HttpStatusCode.Created, (await Entregar(pedido.Numero)).StatusCode);
        Assert.Equal("NE-000003", Assert.Single(_dobles.Entregas).Numero);
    }

    // Todo va al esquema nuevo en un solo SaveChanges; el contexto del legado no interviene.
    [Fact]
    public async Task CA06_LaEntregaSoloEscribeEnElEsquemaNuevo_DeUnaVez()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1), ("MON-24", 1));
        var espia = new EspiaDeGuardado();
        await using var nuevo = Contexto(espia);
        nuevo.Attach(pedido);
        nuevo.Attach(new Numeracion { Tipo = TipoDocumento.NotaEntrega, Ultimo = 2 });
        var servicio = Servicio(new RepositorioEntregas(nuevo), new ContadorDocumentos(nuevo));

        var resultado = await servicio.EntregarAsync(pedido.Numero);

        Assert.True(resultado.Exito);
        Assert.Equal(
            ["entrega Added", "entrega_linea Added", "entrega_linea Added", "numeracion Modified", "pedido Modified"],
            Assert.Single(espia.Guardados).Where(e => !e.StartsWith("pedido_linea")));
    }

    // Para la factura: preparar la entrega no confirma nada; se guarda con lo que venga después.
    [Fact]
    public async Task CA01_PrepararLaEntrega_NoLaConfirma()
    {
        var pedido = await CrearPedido("3", ("MOU-INAL", 1));
        var servicio = Servicio(_dobles, _dobles);

        var entrega = await servicio.PrepararAsync(pedido);

        Assert.Equal(("NE-000003", EstadoPedido.Entregado), (entrega.Numero, pedido.Estado));
        Assert.Empty(_dobles.Entregas);
    }

    ServicioEntregas Servicio(IRepositorioEntregas entregas, IContadorDocumentos contador) =>
        new(_dobles, _dobles, entregas, new ServicioNumeracion(_dobles, contador), TimeProvider.System);

    static NuevoContext Contexto(SaveChangesInterceptor espia) =>
        new(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", new MySqlServerVersion(new Version(8, 0, 36)))
            .AddInterceptors(espia)
            .Options);

    sealed class EspiaDeGuardado : SaveChangesInterceptor
    {
        public List<string[]> Guardados { get; } = [];

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Guardados.Add([.. eventData.Context!.ChangeTracker.Entries()
                .Where(e => e.State != EntityState.Unchanged)
                .Select(e => $"{e.Metadata.GetTableName()} {e.State}")
                .Order()]);
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
        }
    }
}
