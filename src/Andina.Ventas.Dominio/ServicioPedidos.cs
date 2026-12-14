namespace Andina.Ventas.Dominio;

public sealed class ServicioPedidos(IRepositorioClientes clientes, IRepositorioProductos productos,
    IRepositorioPedidos pedidos, ServicioNumeracion numeracion, TimeProvider reloj)
{
    // CA-01
    public async Task<Resultado<Pedido>> CrearAsync(SolicitudPedido solicitud, CancellationToken ct = default)
    {
        if (solicitud.Cliente is null || await clientes.BuscarAsync(solicitud.Cliente, ct) is not { } cliente)
            return Resultado<Pedido>.Falla("El cliente no existe");

        var sucursal = cliente.SucursalPara(null);
        if (!sucursal.Exito) return Resultado<Pedido>.Falla(sucursal.Error);

        var lineas = new List<LineaDocumento>();
        foreach (var pedida in solicitud.Lineas ?? [])
        {
            if (pedida.Producto is null || await productos.BuscarAsync(pedida.Producto, ct) is not { } producto)
                return Resultado<Pedido>.Falla("El producto no existe");
            lineas.Add(Linea(cliente, producto, pedida.Cantidad));
        }

        // CA-06, CA-07, CA-10, CA-11 y CA-12: las reglas de dinero son las de la calculadora.
        var totales = CalculadoraIva.Calcular(lineas.Select(l => l.Calculo), cliente.Lista.IncluyeIva,
            sucursal.Valor.Exenta);

        var pedido = new Pedido
        {
            Numero = await numeracion.SiguienteAsync(TipoDocumento.Pedido, ct), // CA-03
            Cliente = cliente.Codigo,
            NombreCliente = cliente.Nombre,
            Sucursal = sucursal.Valor.Codigo,
            Fecha = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime),
            FechaEntrega = solicitud.FechaEntrega,
            IvaIncluido = cliente.Lista.IncluyeIva,
            Exento = sucursal.Valor.Exenta,
            SumaLineas = totales.SumaLineas,
            Subtotal = totales.Subtotal,
            Iva = totales.Iva,
            Total = totales.Total,
            Lineas = lineas,
        };
        await pedidos.GuardarAsync(pedido, ct);
        return Resultado<Pedido>.Ok(pedido);
    }

    // CA-04, CA-05 y CA-08: precio de la lista y descuento del cliente. Sin precio, el legado propone 0.
    static LineaDocumento Linea(Cliente cliente, Producto producto, decimal cantidad) =>
        LineaDocumento.De(producto, cantidad, cliente.Lista.Precio(producto) ?? 0.00m, cliente.Descuento);
}
