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

/// Pedidos del sistema nuevo.
public interface IRepositorioPedidos
{
    /// Confirma el pedido junto con el número anotado (misma unidad de trabajo).
    Task GuardarAsync(Pedido pedido, CancellationToken ct = default);

    Task<IReadOnlyList<Pedido>> TodosAsync(CancellationToken ct = default);

    /// El pedido queda en la unidad de trabajo: sus cambios se confirman al guardar un documento.
    Task<Pedido?> BuscarAsync(string numero, CancellationToken ct = default);
}

public interface IRepositorioEntregas
{
    /// Confirma la entrega junto con su número y el estado del pedido.
    Task GuardarAsync(Entrega entrega, CancellationToken ct = default);
}

public interface IRepositorioFacturas
{
    /// Confirma la factura, su entrega si es nueva, los números y el estado del pedido: todo o nada.
    Task GuardarAsync(Factura factura, Entrega? entregaNueva, CancellationToken ct = default);

    Task<IReadOnlyList<Factura>> TodasAsync(CancellationToken ct = default);
    Task<Factura?> BuscarAsync(string numero, CancellationToken ct = default);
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

/// Usuarios y roles del legado: solo lectura.
public interface IRepositorioUsuarios
{
    Task<Usuario?> BuscarAsync(string usuario, CancellationToken ct = default);
    Task<RolUsuario?> RolAsync(int id, CancellationToken ct = default);
}

public sealed record EstadoBases(bool Legado, bool Nuevo);

public interface IComprobadorBases
{
    Task<EstadoBases> ComprobarAsync(CancellationToken ct = default);
}
