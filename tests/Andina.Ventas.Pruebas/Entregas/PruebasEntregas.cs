using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Andina.Ventas.Pruebas.Pedidos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Andina.Ventas.Pruebas.Entregas;

public class PruebasEntregas
{
    static async Task<Pedido> PedidoGuardado(Doble doble, string cliente = "8",
        params (string Producto, decimal Cantidad)[] lineas)
    {
        if (lineas.Length == 0) lineas = [("LIB-CONT", 2), ("PAP-A4", 3), ("MOU-INAL", 1)];
        var resultado = await doble.Servicio().CrearAsync(
            new PedidoSolicitado(cliente, null, [.. lineas.Select(l => new LineaSolicitada(l.Producto, l.Cantidad))]));
        return resultado.Valor!;
    }

    static Task<HttpResponseMessage> Entregar(HttpClient api, string numero) =>
        api.PostAsync($"/api/pedidos/{Uri.EscapeDataString(numero)}/entrega", null);

    static async Task<string?> Error(HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString();

    static (string, decimal, decimal, decimal)[] Lineas(IEnumerable<LineaPedido> lineas) =>
        [.. lineas.Select(l => (l.Producto, l.Cantidad, l.Precio, l.Importe))];

    static (string, decimal, decimal, decimal)[] Lineas(IEnumerable<LineaEntrega> lineas) =>
        [.. lineas.Select(l => (l.Producto, l.Cantidad, l.Precio, l.Importe))];

    [Fact]
    public async Task CA01_EntregarUnPedidoPendiente_Responde201YQuedaEntregado()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        var api = ApiEnMemoria.Con(doble);

        var respuesta = await Entregar(api, pedido.Numero);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal("""{"numero":"NE-000001","pedido":"PED-00001","estadoPedido":"Entregado"}""",
            await respuesta.Content.ReadAsStringAsync());
        var entrega = Assert.Single(doble.Entregas);
        Assert.Equal(("NE-000001", "PED-00001", Datos.Hoy), (entrega.Numero, entrega.Pedido, entrega.Fecha));
        Assert.Equal(Lineas(pedido.Lineas), Lineas(entrega.Lineas));
        var detalle = await api.GetFromJsonAsync<JsonElement>("/api/pedidos/PED-00001");
        Assert.Equal("Entregado", detalle.GetProperty("estado").GetString());
        Assert.Equal(2, detalle.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task CA02_UltimaEntregaDelLegadoNE000002_RecibeNE000003()
    {
        var doble = new Doble { Patron = null };
        var pedido = await PedidoGuardado(doble);
        doble.Patron = "NE-{000001}";
        // La de una factura directa del legado queda con referencia 'auto' y no cuenta.
        doble.ReferenciasDelLegado.AddRange(["NE-000001", "NE-000002", "auto"]);

        var entrega = await doble.ServicioEntregas().EntregarAsync(pedido.Numero);

        Assert.Equal("NE-000003", entrega!.Valor!.Numero);
    }

    [Fact]
    public async Task CA02_UltimaEntregaDelSistemaNuevoMayor_SigueLaDelNuevo()
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        doble.ReferenciasDelLegado.Add("NE-000002");
        doble.Contadores[TipoDocumento.NotaEntrega] = 5;

        var entrega = await doble.ServicioEntregas().EntregarAsync(pedido.Numero);

        Assert.Equal("NE-000006", entrega!.Valor!.Numero);
    }

    [Theory]
    [InlineData("8", 63.24, 4.08, 67.32, "LIB-CONT", "PAP-A4", "MOU-INAL", 2, 3, 1)]
    [InlineData("1", 2180.76, 327.11, 2507.87, "LAP-14", "MON-24", "CAB-HDMI", 2, 2, 4)]
    public async Task CA03_LaEntregaLlevaLosMontosDelPedido(string cliente, double subtotal, double iva, double total,
        string a, string b, string c, int cantidadA, int cantidadB, int cantidadC)
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble, cliente, (a, cantidadA), (b, cantidadB), (c, cantidadC));

        var entrega = (await doble.ServicioEntregas().EntregarAsync(pedido.Numero))!.Valor!;

        Assert.Equal(((decimal)subtotal, (decimal)iva, (decimal)total), (entrega.Subtotal, entrega.Iva, entrega.Total));
        Assert.Equal((pedido.Subtotal, pedido.Iva, pedido.Total), (entrega.Subtotal, entrega.Iva, entrega.Total));
    }

    [Theory]
    [InlineData(EstadoPedido.Entregado)]
    [InlineData(EstadoPedido.Facturado)]
    public async Task CA04_PedidoEntregadoOFacturado_409SinCrearNada(EstadoPedido estado)
    {
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        pedido.Estado = estado;

        var respuesta = await Entregar(ApiEnMemoria.Con(doble), pedido.Numero);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("El pedido ya está entregado", await Error(respuesta));
        Assert.Empty(doble.Entregas);
        Assert.False(doble.Contadores.ContainsKey(TipoDocumento.NotaEntrega));
        Assert.Equal(estado, pedido.Estado);
    }

    [Fact]
    public async Task CA05_PedidoQueNoExiste_404()
    {
        var doble = new Doble();

        var respuesta = await Entregar(ApiEnMemoria.Con(doble), "PED-99999");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("El pedido no existe", await Error(respuesta));
        Assert.Empty(doble.Entregas);
    }

    sealed class SinEscribir : SaveChangesInterceptor
    {
        public List<(string, EntityState)> Cambios { get; } = [];

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Cambios.AddRange(eventData.Context!.ChangeTracker.Entries()
                .Where(e => e.State != EntityState.Unchanged).Select(e => (e.Metadata.GetTableName()!, e.State)));
            return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
        }
    }

    [Fact]
    public async Task CA06_EntregarSoloEscribeEnAndinaNuevo()
    {
        var espia = new SinEscribir();
        using var nuevo = new NuevoContext(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", new MySqlServerVersion(new Version(8, 0, 36)))
            .AddInterceptors(espia)
            .Options);
        var pedido = await PedidoGuardado(new Doble(), "8", ("MON-24", 1));
        nuevo.Attach(pedido); // como lo deja la lectura en la base

        var entrega = pedido.Entregar(Datos.Hoy).Valor!;
        entrega.Numero = "NE-000001";
        await new RepositorioEntregas(nuevo).GuardarAsync(entrega);

        // Lo del legado solo se lee (LegadoContext): aquí todo son tablas del esquema nuevo.
        Assert.Equal(
            [("entrega_lineas", EntityState.Added), ("entregas", EntityState.Added), ("pedidos", EntityState.Modified)],
            espia.Cambios.OrderBy(c => c.Item1, StringComparer.Ordinal));
    }

    [Fact]
    public async Task CA07_LaEntregaQueCreaLaFactura_EsIgualALaDeEntregarYLlevaNumero()
    {
        var directa = new Doble();
        var entregada = (await directa.ServicioEntregas().EntregarAsync((await PedidoGuardado(directa)).Numero))!.Valor!;

        // La factura de un pedido Pendiente usa esta operación, que no guarda por su cuenta.
        var doble = new Doble();
        var pedido = await PedidoGuardado(doble);
        var deLaFactura = (await doble.ServicioEntregas().DespacharAsync(pedido)).Valor!;

        Assert.Equal("NE-000001", deLaFactura.Numero);
        Assert.Equal((entregada.Numero, entregada.Pedido, entregada.Fecha, entregada.Total),
            (deLaFactura.Numero, deLaFactura.Pedido, deLaFactura.Fecha, deLaFactura.Total));
        Assert.Equal(Lineas(entregada.Lineas), Lineas(deLaFactura.Lineas));
        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
        Assert.Empty(doble.Entregas);
    }
}
