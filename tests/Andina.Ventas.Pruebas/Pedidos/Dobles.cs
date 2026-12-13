using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.Pedidos;

/// Los maestros de los casos dorados y dobles de los puertos: no se conectan a ninguna base.
public static class Datos
{
    public static readonly ListaPrecios Minorista = new(1, "Minorista", IncluyeIva: true, Factor: 1m);
    public static readonly ListaPrecios Mayorista = new(2, "Mayorista", IncluyeIva: false, Factor: 0.9m);

    public static readonly DateOnly Hoy = new(2026, 12, 12);

    static Cliente Cliente(string codigo, ListaPrecios lista, decimal descuento = 0m, bool exento = false,
        bool bloqueado = false, bool sinSucursal = false) =>
        new(codigo, $"Cliente {codigo}", lista, descuento, exento, bloqueado,
            sinSucursal ? [] : [new SucursalCliente("1", exento)]);

    public static readonly Cliente[] Clientes =
    [
        Cliente("1", Mayorista),
        Cliente("2", Mayorista, descuento: 0.05m),
        // Dos sucursales: la primera paga IVA y la segunda es exenta.
        new("3", "Cliente 3", Minorista, 0m, Exento: false, Bloqueado: false,
            [new SucursalCliente("1", Exenta: false), new SucursalCliente("7", Exenta: true)]),
        Cliente("4", Minorista, exento: true),
        Cliente("5", Minorista, bloqueado: true),
        Cliente("8", Minorista),
        Cliente("9", Minorista, sinSucursal: true),
    ];

    // Como en el legado: el precio se guarda en la lista Minorista y ya trae el IVA.
    static Producto Producto(string codigo, decimal precio, decimal tarifa = 0.15m) =>
        new(codigo, $"Producto {codigo}", tarifa, [new PrecioProducto(1, precio, IncluyeIva: true)]);

    public static readonly Producto[] Productos =
    [
        Producto("CAB-HDMI", 7.82m),
        Producto("LAP-14", 977.50m),
        Producto("LIB-CONT", 18.00m, tarifa: 0m),
        Producto("MON-24", 218.39m),
        Producto("MOU-INAL", 14.94m),
        Producto("PAP-A4", 5.46m),
        Producto("SRV-INST", 28.75m),
        Producto("TEC-USB", 16.68m),
        Producto("TON-85A", 45.89m),
    ];
}

/// Fecha fija para las pruebas.
public sealed class RelojFijo : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public sealed class Doble : IRepositorioClientes, IRepositorioProductos, IReferenciasLegado, IContadorDocumentos,
    IRepositorioPedidos, IRepositorioEntregas, IRepositorioFacturas
{
    public List<string> ReferenciasDelLegado { get; } = [];
    public string? Patron { get; set; }
    public Dictionary<TipoDocumento, int> Contadores { get; } = [];
    public List<Pedido> Guardados { get; } = [];
    public List<Entrega> Entregas { get; } = [];
    public List<Factura> Facturas { get; } = [];

    /// El contador de pedidos.
    public int UltimoNumero
    {
        get => Contadores.GetValueOrDefault(TipoDocumento.Pedido);
        set => Contadores[TipoDocumento.Pedido] = value;
    }

    public ServicioPedidos Servicio() =>
        new(this, this, new ServicioNumeracion(this, this), this, new RelojFijo());

    public ServicioEntregas ServicioEntregas() =>
        new(this, this, new ServicioNumeracion(this, this), new RelojFijo());

    public ServicioFacturas ServicioFacturas() =>
        new(this, this, ServicioEntregas(), new ServicioNumeracion(this, this), new RelojFijo());

    Task<IReadOnlyList<Cliente>> IRepositorioClientes.TodosAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Cliente>>(Datos.Clientes);

    Task<Cliente?> IRepositorioClientes.BuscarAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(Datos.Clientes.FirstOrDefault(c => c.Codigo == codigo));

    Task<IReadOnlyList<Producto>> IRepositorioProductos.TodosAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Producto>>(Datos.Productos);

    Task<Producto?> IRepositorioProductos.BuscarAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(Datos.Productos.FirstOrDefault(p => p.Codigo == codigo));

    public Task<string?> PatronAsync(TipoDocumento tipo, CancellationToken ct = default) =>
        Task.FromResult(Patron);

    public Task<IReadOnlyList<string>> ReferenciasAsync(TipoDocumento tipo, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(ReferenciasDelLegado);

    public Task<int> UltimoAsync(TipoDocumento tipo, CancellationToken ct = default) =>
        Task.FromResult(Contadores.GetValueOrDefault(tipo));

    public Task AnotarAsync(TipoDocumento tipo, int numero, CancellationToken ct = default)
    {
        Contadores[tipo] = numero;
        return Task.CompletedTask;
    }

    public Task GuardarAsync(Entrega entrega, CancellationToken ct = default)
    {
        Entregas.Add(entrega);
        return Task.CompletedTask;
    }

    public Task GuardarAsync(Factura factura, Entrega? entregaNueva, CancellationToken ct = default)
    {
        if (entregaNueva is not null) Entregas.Add(entregaNueva);
        factura.Id = Facturas.Count + 1;
        Facturas.Add(factura);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Factura>> TodasAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Factura>>(Facturas);

    Task<Factura?> IRepositorioFacturas.BuscarAsync(string numero, CancellationToken ct) =>
        Task.FromResult(Facturas.FirstOrDefault(f => f.Numero == numero));

    public Task GuardarAsync(Pedido pedido, CancellationToken ct = default)
    {
        pedido.Id = Guardados.Count + 1; // en la base lo asigna el autoincremental
        Guardados.Add(pedido);
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<Pedido>> IRepositorioPedidos.TodosAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Pedido>>(Guardados);

    Task<Pedido?> IRepositorioPedidos.BuscarAsync(string numero, CancellationToken ct) =>
        Task.FromResult(Guardados.FirstOrDefault(p => p.Numero == numero));
}
