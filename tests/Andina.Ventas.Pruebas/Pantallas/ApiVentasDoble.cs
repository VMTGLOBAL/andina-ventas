using Andina.Ventas.Web.Servicios;

namespace Andina.Ventas.Pruebas.Pantallas;

/// Doble de IApiVentas: responde con lo que se le carga y anota cada llamada.
public sealed class ApiVentasDoble : IApiVentas
{
    public List<Cliente> Clientes { get; } = [];
    public List<Producto> Productos { get; } = [];
    public Dictionary<(string Producto, string Lista), Precio> Precios { get; } = [];
    public List<PedidoResumen> Pedidos { get; } = [];
    public List<FacturaResumen> Facturas { get; } = [];
    public List<PedidoDetalle> DetallesPedido { get; } = [];
    public List<FacturaDetalle> DetallesFactura { get; } = [];

    public RespuestaApi<PedidoCreado> RespuestaCrear { get; set; } =
        new(new("PED-00004", "Pendiente", 30.00m, 4.50m, 34.50m), null);

    public RespuestaApi<FacturaCreada> RespuestaFacturar { get; set; } =
        new(new("001-001-000000005", "PED-00004", 30.00m, 4.50m, 34.50m, "Facturado"), null);

    /// Nula: entrega el pedido cargado en DetallesPedido.
    public RespuestaApi<EntregaCreada>? RespuestaEntregar { get; set; }

    /// Cálculo de mentira: 10 por unidad y 15 % de IVA.
    public Func<PeticionPedido, RespuestaApi<CalculoPedido>> AlCalcular { get; set; } = peticion =>
    {
        var lineas = peticion.Lineas
            .Select(l => new LineaCalculada(l.Producto, $"Producto {l.Producto}", l.Cantidad, 10.00m, l.Cantidad * 10.00m))
            .ToList();
        var subtotal = lineas.Sum(l => l.Importe);
        return new(new(lineas, subtotal, subtotal * 0.15m, subtotal * 1.15m), null);
    };

    public List<string> Llamadas { get; } = [];
    public List<PeticionPedido> Creados { get; } = [];
    public List<PeticionPedido> Calculados { get; } = [];
    public List<(string Usuario, string Clave)> Entradas { get; } = [];

    public Func<string, string, RespuestaApi<SesionUsuario>> AlEntrar { get; set; } = (usuario, _) => new(new(usuario, "Ana Torres",
        "Ventas (taller)", ["inicio", "clientes", "productos", "pedidos", "facturas"], ["entregar", "facturar"]), null);

    public Task<RespuestaApi<SesionUsuario>> EntrarAsync(string usuario, string clave, CancellationToken ct = default)
    {
        Entradas.Add((usuario, clave));
        return Responder("sesion", AlEntrar(usuario, clave));
    }

    public Task<IReadOnlyList<Cliente>> ClientesAsync(CancellationToken ct = default) =>
        Responder<IReadOnlyList<Cliente>>("clientes", [.. Clientes]);

    public Task<IReadOnlyList<Producto>> ProductosAsync(CancellationToken ct = default) =>
        Responder<IReadOnlyList<Producto>>("productos", [.. Productos]);

    public Task<Precio?> PrecioAsync(string producto, string lista, CancellationToken ct = default) =>
        Responder($"precios {producto} {lista}", Precios.GetValueOrDefault((producto, lista)));

    public Task<IReadOnlyList<PedidoResumen>> PedidosAsync(CancellationToken ct = default) =>
        Responder<IReadOnlyList<PedidoResumen>>("pedidos", [.. Pedidos]);

    public Task<IReadOnlyList<FacturaResumen>> FacturasAsync(CancellationToken ct = default) =>
        Responder<IReadOnlyList<FacturaResumen>>("facturas", [.. Facturas]);

    public Task<PedidoDetalle?> PedidoAsync(string numero, CancellationToken ct = default) =>
        Responder($"pedido {numero}", DetallesPedido.SingleOrDefault(p => p.Numero == numero));

    public Task<FacturaDetalle?> FacturaAsync(string numero, CancellationToken ct = default) =>
        Responder($"factura {numero}", DetallesFactura.SingleOrDefault(f => f.Numero == numero));

    public Task<RespuestaApi<CalculoPedido>> CalcularPedidoAsync(PeticionPedido peticion, CancellationToken ct = default)
    {
        Calculados.Add(peticion);
        return Responder("calcular", AlCalcular(peticion));
    }

    public Task<RespuestaApi<PedidoCreado>> CrearPedidoAsync(PeticionPedido peticion, CancellationToken ct = default)
    {
        Creados.Add(peticion);
        return Responder("crear", RespuestaCrear);
    }

    public Task<RespuestaApi<FacturaCreada>> FacturarAsync(string numeroPedido, CancellationToken ct = default) =>
        Responder($"facturar {numeroPedido}", RespuestaFacturar);

    public Task<RespuestaApi<EntregaCreada>> EntregarAsync(string numeroPedido, CancellationToken ct = default)
    {
        if (RespuestaEntregar is { } fija) return Responder($"entregar {numeroPedido}", fija);

        var indice = DetallesPedido.FindIndex(p => p.Numero == numeroPedido);
        DetallesPedido[indice] = DetallesPedido[indice] with { Estado = "Entregado" };
        return Responder($"entregar {numeroPedido}",
            new RespuestaApi<EntregaCreada>(new("1", numeroPedido, "Entregado"), null));
    }

    Task<T> Responder<T>(string llamada, T respuesta)
    {
        Llamadas.Add(llamada);
        return Task.FromResult(respuesta);
    }
}
