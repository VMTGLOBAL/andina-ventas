using System.Net;
using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api.Datos;

/// Traduce las filas del legado al Dominio.
public static class MapeoLegado
{
    // CA-10: el legado guarda los textos con entidades HTML.
    static string Texto(string guardado) => WebUtility.HtmlDecode(guardado);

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
        // La primera sucursal del cliente da su grupo de impuesto y es la que usan sus documentos.
        var sucursalDe = sucursales.GroupBy(s => s.DebtorNo)
            .ToDictionary(g => g.Key, g => g.MinBy(s => s.BranchCode)!);

        return [.. clientes.OrderBy(c => c.DebtorNo).Select(c => new Cliente(
            c.DebtorNo.ToString(),
            Texto(c.Name),
            porLista[c.SalesType],
            (decimal)c.Discount,
            Exento: sucursalDe.GetValueOrDefault(c.DebtorNo) is { } s && !gruposGravados.Contains(s.TaxGroupId), // CA-04
            Bloqueado: bloqueados.Contains(c.CreditStatus), // CA-08
            Sucursal: sucursalDe.GetValueOrDefault(c.DebtorNo)?.BranchCode.ToString()))];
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
