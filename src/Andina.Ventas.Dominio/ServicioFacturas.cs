namespace Andina.Ventas.Dominio;

/// Una factura con el estado actual de su pedido.
public sealed record FacturaDetalle(Factura Factura, EstadoPedido EstadoPedido);

public sealed class ServicioFacturas(IRepositorioPedidos pedidos, IRepositorioClientes clientes,
    IRepositorioEntregas entregas, ServicioEntregas servicioEntregas, IRepositorioFacturas facturas,
    ServicioNumeracion numeracion, TimeProvider reloj)
{
    // CA-01
    public async Task<Resultado<Factura>> FacturarAsync(string numeroPedido, CancellationToken ct = default)
    {
        // CA-08
        if (await pedidos.BuscarAsync(numeroPedido, ct) is not { } pedido)
            return Resultado<Factura>.NoExiste("El pedido no existe");
        // CA-07
        if (pedido.Estado == EstadoPedido.Facturado)
            return Resultado<Factura>.Conflicto("El pedido ya está facturado");
        // CA-43 de specs/pedidos.md: antes de preparar la entrega o de pedir un número.
        if (await clientes.BuscarAsync(pedido.Cliente, ct) is not { } cliente)
            return Resultado<Factura>.Falla("El cliente no existe");
        var admitido = cliente.ParaDocumento();
        if (!admitido.Exito) return admitido.ComoFalla<Factura>();
        // CA-13
        if (pedido.Total <= 0) return Resultado<Factura>.Falla("El total debe ser mayor que 0");

        // CA-02 y CA-03: la entrega que ya existe o, si no hay, una nueva en la misma transacción.
        var entrega = await entregas.DelPedidoAsync(pedido.Numero, ct)
            ?? await servicioEntregas.PrepararAsync(pedido, ct);

        var factura = Factura.De(pedido, entrega.Numero,
            await numeracion.SiguienteAsync(TipoDocumento.Factura, ct), // CA-04
            DateOnly.FromDateTime(reloj.GetLocalNow().DateTime));
        pedido.Estado = EstadoPedido.Facturado;

        await facturas.GuardarAsync(factura, ct);
        return Resultado<Factura>.Ok(factura);
    }

    // CA-10: de la más nueva a la más vieja.
    public async Task<IReadOnlyList<Factura>> ListarAsync(CancellationToken ct = default) =>
        Orden.DelMasNuevoAlMasViejo(await facturas.TodasAsync(ct), f => f.Fecha, f => f.Numero);

    // CA-11
    public async Task<Resultado<FacturaDetalle>> BuscarAsync(string numero, CancellationToken ct = default)
    {
        if (await facturas.BuscarAsync(numero, ct) is not { } factura)
            return Resultado<FacturaDetalle>.NoExiste("La factura no existe");

        var pedido = await pedidos.BuscarAsync(factura.Pedido, ct);
        return Resultado<FacturaDetalle>.Ok(new(factura, pedido?.Estado ?? EstadoPedido.Facturado));
    }
}
