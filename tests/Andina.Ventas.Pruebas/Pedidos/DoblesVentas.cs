using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Pedidos;

/// El API en memoria con dobles de todos los puertos, con los datos de Comercial Andina.
public sealed class DoblesVentas : IRepositorioClientes, IRepositorioProductos, IRepositorioPedidos,
    IRepositorioEntregas, IRepositorioFacturas, IReferenciasLegado, IContadorDocumentos, IPreferenciasLegado
{
    static readonly ListaPrecios Minorista = new(1, "Minorista", IncluyeIva: true, Factor: 1m);
    static readonly ListaPrecios Mayorista = new(2, "Mayorista", IncluyeIva: false, Factor: 0.9m);

    static Cliente Cliente(string codigo, string nombre, ListaPrecios lista, decimal descuento = 0m,
        bool exento = false, bool bloqueado = false) =>
        new(codigo, nombre, lista, descuento, bloqueado, [new Sucursal(codigo, nombre, exento)]);

    static Producto Producto(string codigo, decimal precio, decimal tarifa = 0.15m, string unidad = "und",
        bool inventario = true) =>
        new(codigo, $"Descripción de {codigo}", unidad, tarifa, [new PrecioProducto(1, precio)], inventario);

    public List<Cliente> Clientes { get; } =
    [
        Cliente("1", "Ferretería El Tornillo Feliz", Mayorista),
        Cliente("2", "Distribuidora Los Andes", Mayorista, descuento: 0.05m),
        Cliente("3", "Hotel Mirador del Pacífico", Minorista),
        Cliente("4", "Fundación Manos Unidas", Minorista, exento: true),
        Cliente("7", "Constructora Volcán Alto", Mayorista, bloqueado: true),
        Cliente("8", "María José Ñaupari", Minorista),
        // Casos que no están en los datos: sin sucursal activa y con dos sucursales de distinto grupo.
        new("9", "Sin sucursal", Minorista, 0m, Bloqueado: false, []),
        new("10", "Dos sucursales", Minorista, 0m, Bloqueado: false,
            [new Sucursal("10", "Matriz", Exenta: false), new Sucursal("11", "Zona franca", Exenta: true)]),
    ];

    public List<Producto> Productos { get; } =
    [
        Producto("CAB-HDMI", 7.82m),
        Producto("LAP-14", 977.50m),
        Producto("LIB-CONT", 18.00m, tarifa: 0m),
        Producto("MON-24", 218.39m),
        Producto("MOU-INAL", 14.94m),
        Producto("PAP-A4", 5.46m, unidad: "resma"),
        Producto("SRV-INST", 28.75m, unidad: "hr", inventario: false),
        Producto("TEC-USB", 16.68m),
        Producto("TON-85A", 45.89m),
    ];

    public List<Pedido> Guardados { get; } = [];
    public List<Entrega> Entregas { get; } = [];
    public List<Factura> Facturas { get; } = [];
    public bool FallaElProximoGuardado { get; set; }

    /// Las preferencias de venta del legado, como están en los datos.
    public PreferenciasVenta Preferencias { get; set; } = new(PreciosNegativos: true, DiasEntrega: 1);

    /// Último número de pedido confirmado.
    public int UltimoNumero => _confirmados.GetValueOrDefault(TipoDocumento.Pedido);

    readonly Dictionary<TipoDocumento, int> _confirmados = [], _anotados = [];
    readonly List<Entrega> _entregasAnotadas = [];
    readonly List<(Pedido Pedido, EstadoPedido Estado)> _leidos = [];

    void Confirmar()
    {
        foreach (var (tipo, numero) in _anotados) _confirmados[tipo] = numero;
        _anotados.Clear();
        Entregas.AddRange(_entregasAnotadas);
        _entregasAnotadas.Clear();
        _leidos.Clear();
    }

    // Lo que hace la transacción real cuando falla: no queda nada de lo anotado ni el cambio de estado.
    void Deshacer()
    {
        _anotados.Clear();
        _entregasAnotadas.Clear();
        foreach (var (pedido, estado) in _leidos) pedido.Estado = estado;
        _leidos.Clear();
    }

    void FallarSiToca()
    {
        if (!FallaElProximoGuardado) return;
        FallaElProximoGuardado = false;
        Deshacer();
        throw new InvalidOperationException("La base no respondió");
    }

    Task<IReadOnlyList<Cliente>> IRepositorioClientes.TodosAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Cliente>>(Clientes);

    Task<Cliente?> IRepositorioClientes.BuscarAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(Clientes.FirstOrDefault(c => c.Codigo == codigo));

    Task<IReadOnlyList<Producto>> IRepositorioProductos.TodosAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Producto>>(Productos);

    Task<Producto?> IRepositorioProductos.BuscarAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(Productos.FirstOrDefault(p => p.Codigo == codigo));

    // Como la unidad de trabajo real: el número anotado solo queda si el pedido se guarda.
    Task IRepositorioPedidos.GuardarAsync(Pedido pedido, CancellationToken ct)
    {
        FallarSiToca();
        Guardados.Add(pedido);
        Confirmar();
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<Pedido>> IRepositorioPedidos.TodosAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Pedido>>(Guardados);

    Task<Pedido?> IRepositorioPedidos.BuscarAsync(string numero, CancellationToken ct)
    {
        var pedido = Guardados.FirstOrDefault(p => p.Numero == numero);
        if (pedido is not null) _leidos.Add((pedido, pedido.Estado));
        return Task.FromResult(pedido);
    }

    void IRepositorioEntregas.Agregar(Entrega entrega) => _entregasAnotadas.Add(entrega);

    Task IRepositorioEntregas.GuardarAsync(CancellationToken ct)
    {
        FallarSiToca();
        Confirmar();
        return Task.CompletedTask;
    }

    Task<Entrega?> IRepositorioEntregas.DelPedidoAsync(string pedido, CancellationToken ct) =>
        Task.FromResult(Entregas.FirstOrDefault(e => e.Pedido == pedido));

    Task IRepositorioFacturas.GuardarAsync(Factura factura, CancellationToken ct)
    {
        FallarSiToca();
        Facturas.Add(factura);
        Confirmar();
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<Factura>> IRepositorioFacturas.TodasAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Factura>>(Facturas);

    Task<Factura?> IRepositorioFacturas.BuscarAsync(string numero, CancellationToken ct) =>
        Task.FromResult(Facturas.FirstOrDefault(f => f.Numero == numero));

    // Como en el legado: su último número de cada tipo, y las entregas y pedidos 'auto' que no cuentan.
    Task<string?> IReferenciasLegado.PatronAsync(TipoDocumento tipo, CancellationToken ct) =>
        Task.FromResult<string?>(tipo switch
        {
            TipoDocumento.NotaEntrega => "NE-{000001}",
            TipoDocumento.Factura => "001-001-{000000001}",
            _ => "PED-{00001}",
        });

    Task<IReadOnlyList<string>> IReferenciasLegado.ReferenciasAsync(TipoDocumento tipo, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<string>>(tipo switch
        {
            TipoDocumento.NotaEntrega => ["NE-000001", "NE-000002", "auto"],
            TipoDocumento.Factura => ["001-001-000000001", "001-001-000000004", "001-001-000000002"],
            _ => ["PED-00001", "PED-00002", "PED-00003", "auto"],
        });

    Task<int> IContadorDocumentos.UltimoAsync(TipoDocumento tipo, CancellationToken ct) =>
        Task.FromResult(_confirmados.GetValueOrDefault(tipo));

    Task IContadorDocumentos.AnotarAsync(TipoDocumento tipo, int numero, CancellationToken ct)
    {
        _anotados[tipo] = numero;
        return Task.CompletedTask;
    }

    Task<PreferenciasVenta> IPreferenciasLegado.LeerAsync(CancellationToken ct) => Task.FromResult(Preferencias);

    public HttpClient Api() => Fabrica().CreateClient().ConClave();

    public WebApplicationFactory<LegadoContext> Fabrica() => new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
    {
        b.UseSetting("Nuevo:Migrar", "false");
        b.UseSetting("Api:Clave", ApiDePrueba.Clave);
        b.UseSetting("Claves:Firma", ApiDePrueba.Firma);
        // Si faltara un doble, la prueba falla en lugar de llegar a una base real.
        b.UseSetting("ConnectionStrings:Legado", "Server=127.0.0.1;Port=1;Database=fa_legado;Connection Timeout=2");
        b.UseSetting("ConnectionStrings:Nuevo", "Server=127.0.0.1;Port=1;Database=andina_nuevo;Connection Timeout=2");
        b.ConfigureTestServices(s =>
        {
            s.AddSingleton<IRepositorioClientes>(this);
            s.AddSingleton<IRepositorioProductos>(this);
            s.AddSingleton<IRepositorioPedidos>(this);
            s.AddSingleton<IRepositorioEntregas>(this);
            s.AddSingleton<IRepositorioFacturas>(this);
            s.AddSingleton<IReferenciasLegado>(this);
            s.AddSingleton<IContadorDocumentos>(this);
            s.AddSingleton<IPreferenciasLegado>(this);
        });
    });
}
