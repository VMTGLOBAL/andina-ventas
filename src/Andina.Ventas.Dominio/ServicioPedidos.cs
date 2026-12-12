namespace Andina.Ventas.Dominio;

public sealed record LineaSolicitada(string Producto, decimal? Cantidad, decimal? Precio = null, decimal? Descuento = null);

public sealed record PedidoSolicitado(string? Cliente, DateOnly? FechaEntrega, IReadOnlyList<LineaSolicitada> Lineas,
    string? Sucursal = null);

public sealed class ServicioPedidos(IRepositorioClientes clientes, IRepositorioProductos productos,
    ServicioNumeracion numeracion, IRepositorioPedidos pedidos, TimeProvider reloj)
{
    // CA-01: se valida antes de pedir número, para que un rechazo no consuma ninguno.
    public async Task<Resultado<Pedido>> CrearAsync(PedidoSolicitado solicitado, CancellationToken ct = default)
    {
        var armado = await CalcularAsync(solicitado, ct);
        if (!armado.Exito) return armado;

        // CA-03
        armado.Valor.Numero = await numeracion.SiguienteAsync(TipoDocumento.Pedido, ct);
        await pedidos.GuardarAsync(armado.Valor, ct);
        return armado;
    }

    // CA-33: el mismo pedido que se guardaría, sin número y sin guardar.
    public async Task<Resultado<Pedido>> CalcularAsync(PedidoSolicitado solicitado, CancellationToken ct = default)
    {
        static Resultado<Pedido> Falla(string error) => Resultado<Pedido>.Falla(error);

        // CA-16
        Cliente? cliente = null;
        if (!string.IsNullOrWhiteSpace(solicitado.Cliente))
        {
            cliente = await clientes.BuscarAsync(solicitado.Cliente, ct);
            if (cliente is null) return Falla("El cliente no existe");
        }

        var lineas = new List<LineaPorArmar>(solicitado.Lineas.Count);
        foreach (var linea in solicitado.Lineas)
        {
            if (await productos.BuscarAsync(linea.Producto, ct) is not { } producto)
                return Falla($"El producto {linea.Producto} no existe");
            if (linea.Cantidad is not { } cantidad) return Falla("Falta la cantidad");
            lineas.Add(new LineaPorArmar(producto, cantidad, linea.Precio, linea.Descuento));
        }

        var sucursal = string.IsNullOrWhiteSpace(solicitado.Sucursal) ? cliente?.Sucursal : solicitado.Sucursal;
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);
        return Pedido.Crear(cliente, sucursal, hoy, solicitado.FechaEntrega, lineas);
    }

    // CA-34: del más nuevo al más viejo.
    public async Task<IReadOnlyList<Pedido>> ListarAsync(CancellationToken ct = default) =>
        [.. (await pedidos.TodosAsync(ct)).OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id)];

    public Task<Pedido?> BuscarAsync(string numero, CancellationToken ct = default) => pedidos.BuscarAsync(numero, ct);
}
