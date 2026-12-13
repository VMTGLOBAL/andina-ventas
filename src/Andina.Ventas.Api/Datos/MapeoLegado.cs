using System.Net;
using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api.Datos;

/// Traduce las filas del legado al Dominio.
public static class MapeoLegado
{
    // CA-10: el legado guarda los textos con entidades HTML.
    static string Texto(string guardado) => WebUtility.HtmlDecode(guardado);

    public static Usuario Usuario(FilaUsuario fila) =>
        new(fila.UserId, Texto(fila.RealName), fila.Password, fila.RoleId, fila.Inactive);

    // El legado guarda secciones y áreas separadas por «;», a veces repetidas (A-14).
    public static RolUsuario Rol(FilaRol fila) =>
        new(Texto(fila.Role), Codigos(fila.Sections), Codigos(fila.Areas), fila.Inactive);

    static HashSet<int> Codigos(string? lista) =>
    [
        .. (lista ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => int.TryParse(c, out var codigo) ? codigo : 0).Where(c => c > 0),
    ];

    public static ListaPrecios Lista(FilaLista fila) =>
        new(fila.Id, Texto(fila.SalesType), fila.TaxIncluded, (decimal)fila.Factor);

    public static IReadOnlyList<Cliente> Clientes(
        IEnumerable<FilaCliente> clientes,
        IEnumerable<FilaSucursal> sucursales,
        IEnumerable<FilaLista> listas,
        IEnumerable<FilaEstadoCredito> estados,
        IEnumerable<FilaGrupoImpuesto> grupos,
        IEnumerable<FilaTipoImpuesto> tipos)
    {
        var porLista = listas.ToDictionary(l => l.Id, Lista);
        var bloqueados = estados.Where(e => e.DissallowInvoices).Select(e => e.Id).ToHashSet();
        var gravados = tipos.Where(t => t.Rate > 0).Select(t => t.Id).ToHashSet();
        var gruposGravados = grupos.Where(g => gravados.Contains(g.TaxTypeId)).Select(g => g.TaxGroupId).ToHashSet();
        // El grupo de impuesto está en la sucursal; la primera es la que se usa por defecto.
        var sucursalesDe = sucursales.OrderBy(s => s.BranchCode).ToLookup(s => s.DebtorNo,
            s => new SucursalCliente(s.BranchCode.ToString(), Exenta: !gruposGravados.Contains(s.TaxGroupId)));

        return [.. clientes.OrderBy(c => c.DebtorNo).Select(c => new Cliente(
            c.DebtorNo.ToString(),
            Texto(c.Name),
            porLista[c.SalesType],
            (decimal)c.Discount,
            Exento: sucursalesDe[c.DebtorNo].FirstOrDefault()?.Exenta ?? false, // CA-04
            Bloqueado: bloqueados.Contains(c.CreditStatus), // CA-08
            Sucursales: [.. sucursalesDe[c.DebtorNo]]))];
    }

    public static IReadOnlyList<Producto> Productos(
        IEnumerable<FilaProducto> productos,
        IEnumerable<FilaPrecio> precios,
        IEnumerable<FilaLista> listas,
        IEnumerable<FilaTipoImpuestoProducto> tiposProducto,
        IEnumerable<FilaExencion> exenciones,
        IEnumerable<FilaTipoImpuesto> tipos)
    {
        var conIva = listas.ToDictionary(l => l.Id, l => l.TaxIncluded);
        var preciosDe = precios.ToLookup(p => p.StockId, StringComparer.OrdinalIgnoreCase);
        var marcados = tiposProducto.Where(t => t.Exempt).Select(t => t.Id).ToHashSet();
        var exceptuados = exenciones.Select(e => (e.ItemTaxTypeId, e.TaxTypeId)).ToHashSet();
        var impuestos = tipos.ToList();

        // CA-03: tarifa 0 para los productos marcados exentos o exceptuados del IVA.
        decimal Tarifa(int tipoProducto) => marcados.Contains(tipoProducto)
            ? 0m
            : (decimal)impuestos.Where(t => !exceptuados.Contains((tipoProducto, t.Id)))
                .Select(t => t.Rate).DefaultIfEmpty(0).Max() / 100m;

        return [.. productos.OrderBy(p => p.StockId, StringComparer.Ordinal).Select(p => new Producto(
            p.StockId,
            Texto(p.Description),
            Tarifa(p.TaxTypeId),
            [.. preciosDe[p.StockId].Select(x => new PrecioProducto(x.SalesTypeId, (decimal)x.Price, conIva[x.SalesTypeId]))]))];
    }
}
