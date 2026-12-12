namespace Andina.Ventas.Dominio;

public sealed record LineaSolicitada(string Producto, decimal Cantidad);

public sealed record PedidoSolicitado(string? Cliente, DateOnly? FechaEntrega, IReadOnlyList<LineaSolicitada> Lineas);

public sealed class ServicioPedidos(IRepositorioClientes clientes, IRepositorioProductos productos,
    ServicioNumeracion numeracion, IRepositorioPedidos pedidos, TimeProvider reloj)
{
    // CA-01: se valida antes de pedir número, para que un rechazo no consuma ninguno.
    public async Task<Resultado<Pedido>> CrearAsync(PedidoSolicitado solicitado, CancellationToken ct = default)
    {
        var armado = await ArmarAsync(solicitado, ct);
        if (!armado.Exito) return armado;

        // CA-03
        armado.Valor.Numero = await numeracion.SiguienteAsync(TipoDocumento.Pedido, ct);
        await pedidos.GuardarAsync(armado.Valor, ct);
        return armado;
    }

    /// Lee los maestros y arma el pedido, sin número y sin guardar.
    async Task<Resultado<Pedido>> ArmarAsync(PedidoSolicitado solicitado, CancellationToken ct)
    {
        Cliente? cliente = null;
        if (!string.IsNullOrWhiteSpace(solicitado.Cliente))
        {
            cliente = await clientes.BuscarAsync(solicitado.Cliente, ct);
            if (cliente is null) return Resultado<Pedido>.Falla("El cliente no existe");
        }

        var lineas = new List<(Producto, decimal)>(solicitado.Lineas.Count);
        foreach (var linea in solicitado.Lineas)
        {
            if (await productos.BuscarAsync(linea.Producto, ct) is not { } producto)
                return Resultado<Pedido>.Falla($"El producto {linea.Producto} no existe");
            lineas.Add((producto, linea.Cantidad));
        }

        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);
        return Pedido.Crear(cliente, cliente?.Sucursal, hoy, solicitado.FechaEntrega, lineas);
    }
}
