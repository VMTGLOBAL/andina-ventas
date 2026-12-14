namespace Andina.Ventas.Dominio;

public interface IRepositorioClientes
{
    Task<IReadOnlyList<Cliente>> TodosAsync(CancellationToken ct = default);
    Task<Cliente?> BuscarAsync(string codigo, CancellationToken ct = default);
}

public interface IRepositorioProductos
{
    Task<IReadOnlyList<Producto>> TodosAsync(CancellationToken ct = default);
    Task<Producto?> BuscarAsync(string codigo, CancellationToken ct = default);
}

public interface IRepositorioListas
{
    Task<ListaPrecios?> BuscarPorNombreAsync(string nombre, CancellationToken ct = default);
}

public interface IRepositorioPedidos
{
    /// Guarda el pedido junto con lo anotado en la misma unidad de trabajo (su número): todo o nada.
    Task GuardarAsync(Pedido pedido, CancellationToken ct = default);

    Task<IReadOnlyList<Pedido>> TodosAsync(CancellationToken ct = default);
    Task<Pedido?> BuscarAsync(string numero, CancellationToken ct = default);
}

public interface IRepositorioEntregas
{
    /// La deja anotada en la unidad de trabajo, sin confirmar.
    void Agregar(Entrega entrega);

    /// Confirma de una vez todo lo anotado: la entrega, el estado del pedido y su número.
    Task GuardarAsync(CancellationToken ct = default);

    Task<Entrega?> DelPedidoAsync(string pedido, CancellationToken ct = default);
}

public interface IRepositorioFacturas
{
    /// Guarda la factura junto con lo anotado (entrega, estado del pedido y números): todo o nada.
    Task GuardarAsync(Factura factura, CancellationToken ct = default);

    Task<IReadOnlyList<Factura>> TodasAsync(CancellationToken ct = default);
    Task<Factura?> BuscarAsync(string numero, CancellationToken ct = default);
}

/// Usuarios y roles del legado. Solo se consultan.
public interface IRepositorioUsuarios
{
    Task<Usuario?> BuscarAsync(string usuario, CancellationToken ct = default);
    Task<Rol?> RolAsync(int id, CancellationToken ct = default);
}

/// Preferencias de venta que fija la empresa en el legado (sys_prefs).
public sealed record PreferenciasVenta(bool PreciosNegativos, int DiasEntrega);

public interface IPreferenciasLegado
{
    Task<PreferenciasVenta> LeerAsync(CancellationToken ct = default);
}

/// Numeración que ya usa el legado.
public interface IReferenciasLegado
{
    Task<string?> PatronAsync(TipoDocumento tipo, CancellationToken ct = default);
    Task<IReadOnlyList<string>> ReferenciasAsync(TipoDocumento tipo, CancellationToken ct = default);
}

/// Último número dado por el sistema nuevo.
public interface IContadorDocumentos
{
    Task<int> UltimoAsync(TipoDocumento tipo, CancellationToken ct = default);

    /// No confirma por sí solo: se guarda junto con el documento.
    Task AnotarAsync(TipoDocumento tipo, int numero, CancellationToken ct = default);
}

public sealed record EstadoBases(bool Legado, bool Nuevo);

public interface IComprobadorBases
{
    Task<EstadoBases> ComprobarAsync(CancellationToken ct = default);
}
