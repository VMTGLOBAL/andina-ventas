namespace Andina.Ventas.Dominio;

public sealed class ServicioEntregas(IRepositorioPedidos pedidos, IRepositorioClientes clientes,
    IRepositorioEntregas entregas, ServicioNumeracion numeracion, TimeProvider reloj)
{
    // CA-01
    public async Task<Resultado<Entrega>> EntregarAsync(string numeroPedido, CancellationToken ct = default)
    {
        // CA-05
        if (await pedidos.BuscarAsync(numeroPedido, ct) is not { } pedido)
            return Resultado<Entrega>.NoExiste("El pedido no existe");
        // CA-04
        if (pedido.Estado != EstadoPedido.Pendiente)
            return Resultado<Entrega>.Conflicto("El pedido ya está entregado");
        // CA-08: el cliente pudo bloquearse o desactivarse después de crear el pedido.
        if (await clientes.BuscarAsync(pedido.Cliente, ct) is not { } cliente)
            return Resultado<Entrega>.Falla("El cliente no existe");
        var admitido = cliente.ParaDocumento();
        if (!admitido.Exito) return admitido.ComoFalla<Entrega>();

        var entrega = await PrepararAsync(pedido, ct);
        await entregas.GuardarAsync(ct);
        return Resultado<Entrega>.Ok(entrega);
    }

    /// Crea la entrega de un pedido pendiente y lo marca entregado, sin confirmar: quien la llama la guarda
    /// en su misma transacción (la factura, cuando el pedido no tiene entrega).
    public async Task<Entrega> PrepararAsync(Pedido pedido, CancellationToken ct = default)
    {
        // CA-02: toda entrega lleva número.
        var numero = await numeracion.SiguienteAsync(TipoDocumento.NotaEntrega, ct);
        var entrega = Entrega.De(pedido, numero, DateOnly.FromDateTime(reloj.GetLocalNow().DateTime));
        entregas.Agregar(entrega);
        pedido.Estado = EstadoPedido.Entregado;
        return entrega;
    }
}
