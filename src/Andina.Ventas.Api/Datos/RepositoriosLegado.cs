using System.Globalization;
using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Andina.Ventas.Api.Datos;

// Los maestros son pequeños: se leen las tablas y se unen en memoria (MapeoLegado).

public sealed class RepositorioClientes(LegadoContext legado) : IRepositorioClientes
{
    public Task<IReadOnlyList<Cliente>> TodosAsync(CancellationToken ct = default) =>
        LeerAsync(legado.Clientes, legado.Sucursales, ct);

    public async Task<Cliente?> BuscarAsync(string codigo, CancellationToken ct = default)
    {
        if (!int.TryParse(codigo, NumberStyles.None, CultureInfo.InvariantCulture, out var numero)) return null;

        var clientes = await LeerAsync(
            legado.Clientes.Where(c => c.DebtorNo == numero),
            legado.Sucursales.Where(s => s.DebtorNo == numero), ct);
        return clientes.SingleOrDefault();
    }

    async Task<IReadOnlyList<Cliente>> LeerAsync(IQueryable<FilaCliente> clientes, IQueryable<FilaSucursal> sucursales,
        CancellationToken ct) => MapeoLegado.Clientes(
            await clientes.ToListAsync(ct),
            await sucursales.ToListAsync(ct),
            await legado.Listas.ToListAsync(ct),
            await legado.EstadosCredito.ToListAsync(ct),
            await legado.GruposImpuesto.ToListAsync(ct),
            await legado.TiposImpuesto.ToListAsync(ct));
}

public sealed class RepositorioProductos(LegadoContext legado) : IRepositorioProductos
{
    public Task<IReadOnlyList<Producto>> TodosAsync(CancellationToken ct = default) =>
        LeerAsync(legado.Productos, legado.Precios, ct);

    public async Task<Producto?> BuscarAsync(string codigo, CancellationToken ct = default)
    {
        var productos = await LeerAsync(
            legado.Productos.Where(p => p.StockId == codigo),
            legado.Precios.Where(p => p.StockId == codigo), ct);
        return productos.SingleOrDefault();
    }

    async Task<IReadOnlyList<Producto>> LeerAsync(IQueryable<FilaProducto> productos, IQueryable<FilaPrecio> precios,
        CancellationToken ct) => MapeoLegado.Productos(
            await productos.ToListAsync(ct),
            await precios.ToListAsync(ct),
            await legado.TiposImpuestoProducto.ToListAsync(ct),
            await legado.Exenciones.ToListAsync(ct),
            await legado.TiposImpuesto.ToListAsync(ct));
}

public sealed class RepositorioListas(LegadoContext legado) : IRepositorioListas
{
    public async Task<ListaPrecios?> BuscarPorNombreAsync(string nombre, CancellationToken ct = default) =>
        (await legado.Listas.ToListAsync(ct))
            .Select(MapeoLegado.Lista)
            .FirstOrDefault(l => l.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase));
}

public sealed class PreferenciasLegado(LegadoContext legado) : IPreferenciasLegado
{
    static readonly string[] Nombres = ["allow_negative_prices", "default_delivery_required"];

    public async Task<PreferenciasVenta> LeerAsync(CancellationToken ct = default) => MapeoLegado.Preferencias(
        await legado.Preferencias.Where(p => Nombres.Contains(p.Name)).ToListAsync(ct));
}

public sealed class ReferenciasLegado(LegadoContext legado) : IReferenciasLegado
{
    public async Task<string?> PatronAsync(TipoDocumento tipo, CancellationToken ct = default)
    {
        var numeroTipo = (int)tipo;
        var formato = await legado.FormatosNumero
            .Where(f => f.TransType == numeroTipo && !f.Inactive)
            .OrderByDescending(f => f.Default).ThenBy(f => f.Id)
            .FirstOrDefaultAsync(ct);
        return formato is null ? null : formato.Prefix + formato.Pattern;
    }

    public async Task<IReadOnlyList<string>> ReferenciasAsync(TipoDocumento tipo, CancellationToken ct = default)
    {
        var numeroTipo = (int)tipo;
        // Pedidos y cotizaciones están en sales_orders; facturas y entregas, en debtor_trans.
        var consulta = tipo is TipoDocumento.Pedido or TipoDocumento.Cotizacion
            ? legado.Pedidos.Where(p => p.TransType == numeroTipo).Select(p => p.Reference)
            : legado.Transacciones.Where(t => t.Type == numeroTipo).Select(t => t.Reference);
        return await consulta.ToListAsync(ct);
    }
}

public sealed class RepositorioUsuarios(LegadoContext legado) : IRepositorioUsuarios
{
    // La comparación del nombre es la de la base, como en el legado (no distingue mayúsculas).
    public async Task<Usuario?> BuscarAsync(string usuario, CancellationToken ct = default) =>
        await legado.Usuarios.FirstOrDefaultAsync(u => u.UserId == usuario, ct) is { } fila
            ? MapeoLegado.Usuario(fila)
            : null;

    public async Task<Rol?> RolAsync(int id, CancellationToken ct = default) =>
        await legado.Roles.FirstOrDefaultAsync(r => r.Id == id, ct) is { } fila ? MapeoLegado.Rol(fila) : null;
}
