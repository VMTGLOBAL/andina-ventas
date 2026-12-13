namespace Andina.Ventas.Dominio;

public sealed class ServicioEntregas(IRepositorioPedidos pedidos, IRepositorioEntregas entregas,
    ServicioNumeracion numeracion, TimeProvider reloj)
{
    /// Null si el pedido no existe (CA-05).
    public async Task<Resultado<Entrega>?> EntregarAsync(string numeroPedido, CancellationToken ct = default)
    {
        if (await pedidos.BuscarAsync(numeroPedido, ct) is not { } pedido) return null;

        var despacho = await DespacharAsync(pedido, ct);
        if (despacho.Exito) await entregas.GuardarAsync(despacho.Valor, ct);
        return despacho;
    }

    // CA-07: prepara y numera la entrega sin guardarla; la factura la confirma junto con ella.
    public async Task<Resultado<Entrega>> DespacharAsync(Pedido pedido, CancellationToken ct = default)
    {
        var entrega = pedido.Entregar(DateOnly.FromDateTime(reloj.GetLocalNow().DateTime));
        // CA-02: toda entrega lleva número; se pide después de validar, para que un rechazo no consuma ninguno.
        if (entrega.Exito) entrega.Valor.Numero = await numeracion.SiguienteAsync(TipoDocumento.NotaEntrega, ct);
        return entrega;
    }
}
