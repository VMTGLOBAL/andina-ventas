namespace Andina.Ventas.Dominio;

public sealed class ServicioPedidos(IRepositorioClientes clientes, IRepositorioProductos productos,
    IRepositorioPedidos pedidos, ServicioNumeracion numeracion, IPreferenciasLegado preferencias, TimeProvider reloj)
{
    // CA-01
    public async Task<Resultado<Pedido>> CrearAsync(SolicitudPedido solicitud, CancellationToken ct = default)
    {
        var calculo = await CalcularAsync(solicitud, ct);
        if (!calculo.Exito) return calculo.ComoFalla<Pedido>();

        var (cliente, sucursal, lineas, totales) = calculo.Valor;
        var fecha = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime); // CA-13
        // CA-38: si no la indican, los días de entrega del legado.
        var entrega = solicitud.FechaEntrega ?? fecha.AddDays((await preferencias.LeerAsync(ct)).DiasEntrega);
        var pedido = new Pedido
        {
            // CA-03 y CA-36: el número se confirma al guardar; si falla, queda libre.
            Numero = await numeracion.SiguienteAsync(TipoDocumento.Pedido, ct),
            // CA-35: se copia todo lo que puede cambiar en los maestros.
            Cliente = cliente.Codigo,
            NombreCliente = cliente.Nombre,
            Sucursal = sucursal.Codigo,
            Fecha = fecha,
            FechaEntrega = entrega,
            IvaIncluido = cliente.Lista.IncluyeIva,
            Exento = sucursal.Exenta,
            SumaLineas = totales.SumaLineas,
            Subtotal = totales.Subtotal,
            Iva = totales.Iva,
            Total = totales.Total,
            Lineas = lineas,
        };
        await pedidos.GuardarAsync(pedido, ct);
        return Resultado<Pedido>.Ok(pedido);
    }

    // CA-33: las mismas reglas que al crear, sin número y sin guardar.
    public async Task<Resultado<PedidoCalculado>> CalcularAsync(SolicitudPedido solicitud, CancellationToken ct = default)
    {
        static Resultado<PedidoCalculado> Rechazo(string mensaje) => Resultado<PedidoCalculado>.Falla(mensaje);

        // CA-39 y CA-40: antes que cualquier regla de negocio. Una línea nula se rechaza abajo (CA-16).
        if (solicitud.Lineas?.Any(l => l is not null && !CantidadAdmitida(l.Cantidad)) == true)
            return Resultado<PedidoCalculado>.PeticionMala("La cantidad debe ser mayor que 0 y no pasar de 1000");

        // CA-13
        if (string.IsNullOrWhiteSpace(solicitud.Cliente)) return Rechazo("Falta el cliente");
        // CA-16
        if (await clientes.BuscarAsync(solicitud.Cliente, ct) is not { } cliente) return Rechazo("El cliente no existe");
        // CA-21
        var admitido = cliente.ParaDocumento();
        if (!admitido.Exito) return Rechazo(admitido.Error);

        // CA-25 y CA-13
        var sucursal = cliente.SucursalPara(solicitud.Sucursal);
        if (!sucursal.Exito)
            return Rechazo(string.IsNullOrWhiteSpace(solicitud.Sucursal) ? "Falta la sucursal" : sucursal.Error);

        // CA-14
        if (solicitud.Lineas is not { Count: > 0 } pedidas) return Rechazo("El pedido no tiene líneas");

        var lineas = new List<LineaDocumento>();
        foreach (var pedida in pedidas)
        {
            // CA-16 y CA-41
            if (pedida?.Producto is not { } codigo || await productos.BuscarAsync(codigo, ct) is not { } producto)
                return Rechazo("El producto no existe");

            var linea = Linea(cliente, producto, pedida.Cantidad!.Value);
            // CA-37
            if (linea.Precio < 0 && (producto.DeInventario || !(await preferencias.LeerAsync(ct)).PreciosNegativos))
                return Rechazo("El precio no puede ser menor que 0");

            lineas.Add(linea);
        }

        // CA-06, CA-07, CA-10, CA-11 y CA-12: las reglas de dinero son las de la calculadora.
        var totales = CalculadoraIva.Calcular(lineas.Select(l => l.Calculo), cliente.Lista.IncluyeIva,
            sucursal.Valor.Exenta);
        // CA-44
        if (totales.Total <= 0) return Rechazo("El total debe ser mayor que 0");

        return Resultado<PedidoCalculado>.Ok(new(cliente, sucursal.Valor, lineas, totales));
    }

    // CA-39: mayor que 0 a los 4 decimales que se guardan. CA-40: hasta 1000, tal como llegó.
    static bool CantidadAdmitida(decimal? cantidad) =>
        cantidad is { } valor && valor <= 1000 && Math.Round(valor, 4, MidpointRounding.AwayFromZero) > 0;

    // CA-34: del más nuevo al más viejo.
    public async Task<IReadOnlyList<Pedido>> ListarAsync(CancellationToken ct = default) =>
        Orden.DelMasNuevoAlMasViejo(await pedidos.TodosAsync(ct), p => p.Fecha, p => p.Numero);

    // CA-34
    public async Task<Resultado<Pedido>> BuscarAsync(string numero, CancellationToken ct = default) =>
        await pedidos.BuscarAsync(numero, ct) is { } pedido
            ? Resultado<Pedido>.Ok(pedido)
            : Resultado<Pedido>.NoExiste("El pedido no existe");

    // CA-42: siempre el precio de la lista (CA-04 y CA-05) y el descuento del cliente (CA-08).
    // Sin precio en la lista ni en la base, el legado propone 0.
    static LineaDocumento Linea(Cliente cliente, Producto producto, decimal cantidad) =>
        LineaDocumento.De(producto, cantidad, cliente.Lista.Precio(producto) ?? 0.00m, cliente.Descuento);
}
