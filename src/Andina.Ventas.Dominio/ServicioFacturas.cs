namespace Andina.Ventas.Dominio;

/// Una factura con el estado actual de su pedido.
public sealed record DetalleFactura(Factura Factura, EstadoPedido EstadoPedido);

public sealed class ServicioFacturas(IRepositorioPedidos pedidos, IRepositorioFacturas facturas, ServicioEntregas entregas,
    ServicioNumeracion numeracion, TimeProvider reloj)
{
    /// Null si el pedido no existe (CA-08).
    public async Task<Resultado<Factura>?> FacturarAsync(string numeroPedido, CancellationToken ct = default)
    {
        if (await pedidos.BuscarAsync(numeroPedido, ct) is not { } pedido) return null;

        // CA-02 y CA-03: sin entrega se crea antes; si ya la tiene, no se crea otra.
        Entrega? nueva = null;
        if (pedido.Estado == EstadoPedido.Pendiente)
        {
            var despacho = await entregas.DespacharAsync(pedido, ct);
            if (!despacho.Exito) return Resultado<Factura>.Falla(despacho.Error);
            nueva = despacho.Valor;
        }

        var factura = pedido.Facturar(DateOnly.FromDateTime(reloj.GetLocalNow().DateTime));
        if (!factura.Exito) return factura;

        // CA-04
        factura.Valor.Numero = await numeracion.SiguienteAsync(TipoDocumento.Factura, ct);
        await facturas.GuardarAsync(factura.Valor, nueva, ct);
        return factura;
    }

    // CA-10: de la más nueva a la más vieja.
    public async Task<IReadOnlyList<Factura>> ListarAsync(CancellationToken ct = default) =>
        [.. (await facturas.TodasAsync(ct)).OrderByDescending(f => f.Fecha).ThenByDescending(f => f.Id)];

    // CA-11
    public async Task<DetalleFactura?> BuscarAsync(string numero, CancellationToken ct = default)
    {
        if (await facturas.BuscarAsync(numero, ct) is not { } factura) return null;

        var pedido = await pedidos.BuscarAsync(factura.Pedido, ct);
        return new DetalleFactura(factura, pedido?.Estado ?? EstadoPedido.Facturado);
    }
}
