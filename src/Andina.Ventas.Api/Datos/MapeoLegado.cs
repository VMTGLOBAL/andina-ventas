using System.Globalization;
using System.Net;
using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api.Datos;

/// Traduce las filas del legado al Dominio.
public static class MapeoLegado
{
    // CA-10: el legado guarda los textos con entidades HTML.
    static string Texto(string guardado) => WebUtility.HtmlDecode(guardado);

    public static Usuario Usuario(FilaUsuario fila) =>
        new(Texto(fila.UserId), Texto(fila.RealName), fila.Password, fila.RoleId, fila.Inactive);

    public static Rol Rol(FilaRol fila) =>
        new(fila.Id, Texto(fila.Role), fila.Inactive, Codigos(fila.Sections), Codigos(fila.Areas));

    static HashSet<int> Codigos(string? lista) => (lista ?? "")
        .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(c => int.TryParse(c, NumberStyles.None, CultureInfo.InvariantCulture, out var codigo) ? codigo : 0)
        .ToHashSet();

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
        // CA-24: las sucursales y los clientes inactivos no existen para la venta.
        var sucursalesDe = sucursales.Where(s => !s.Inactive).OrderBy(s => s.BranchCode).ToLookup(
            s => s.DebtorNo,
            s => new Sucursal(s.BranchCode.ToString(), Texto(s.BranchRef),
                Exenta: !gruposGravados.Contains(s.TaxGroupId))); // CA-04 y CA-23

        return [.. clientes.Where(c => !c.Inactive).OrderBy(c => c.DebtorNo).Select(c => new Cliente(
            c.DebtorNo.ToString(),
            Texto(c.Name),
            porLista[c.SalesType],
            (decimal)c.Discount,
            Bloqueado: bloqueados.Contains(c.CreditStatus), // CA-08
            [.. sucursalesDe[c.DebtorNo]]))];
    }

    public static IReadOnlyList<Producto> Productos(
        IEnumerable<FilaProducto> productos,
        IEnumerable<FilaPrecio> precios,
        IEnumerable<FilaTipoImpuestoProducto> tiposProducto,
        IEnumerable<FilaExencion> exenciones,
        IEnumerable<FilaTipoImpuesto> tipos)
    {
        var preciosDe = precios.ToLookup(p => p.StockId, StringComparer.OrdinalIgnoreCase);
        var marcados = tiposProducto.Where(t => t.Exempt).Select(t => t.Id).ToHashSet();
        var exceptuados = exenciones.Select(e => (e.ItemTaxTypeId, e.TaxTypeId)).ToHashSet();
        var impuestos = tipos.ToList();

        // CA-03: tarifa 0 para los productos marcados exentos o exceptuados del IVA.
        decimal Tarifa(int tipoProducto) => marcados.Contains(tipoProducto)
            ? 0m
            : (decimal)impuestos.Where(t => !exceptuados.Contains((tipoProducto, t.Id)))
                .Select(t => t.Rate).DefaultIfEmpty(0).Max() / 100m;

        // CA-24: fuera los inactivos, los no_sale y los activos fijos (mb_flag F).
        var vendibles = productos.Where(p => !p.Inactive && !p.NoSale && p.MbFlag != "F");

        return [.. vendibles.OrderBy(p => p.StockId, StringComparer.Ordinal).Select(p => new Producto(
            p.StockId,
            Texto(p.Description),
            Texto(p.Units),
            Tarifa(p.TaxTypeId),
            [.. preciosDe[p.StockId].Select(x => new PrecioProducto(x.SalesTypeId, (decimal)x.Price))],
            DeInventario: p.MbFlag != "D"))]; // CA-37
    }

    // CA-37 y CA-38
    public static PreferenciasVenta Preferencias(IEnumerable<FilaPreferencia> filas)
    {
        var valores = filas.ToDictionary(f => f.Name, f => f.Value);
        int Numero(string nombre) => int.TryParse(valores.GetValueOrDefault(nombre), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out var valor) ? valor : 0;

        return new(PreciosNegativos: Numero("allow_negative_prices") != 0,
            DiasEntrega: Numero("default_delivery_required"));
    }
}
