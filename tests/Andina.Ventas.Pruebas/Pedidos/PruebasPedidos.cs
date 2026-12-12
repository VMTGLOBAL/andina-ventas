using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;

namespace Andina.Ventas.Pruebas.Pedidos;

public class PruebasPedidos
{
    static async Task<Pedido> Crear(string cliente, params (string Producto, decimal Cantidad)[] lineas)
    {
        var resultado = await new Doble().Servicio().CrearAsync(
            new PedidoSolicitado(cliente, null, [.. lineas.Select(l => new LineaSolicitada(l.Producto, l.Cantidad))]));
        Assert.True(resultado.Exito, resultado.Error);
        return resultado.Valor;
    }

    static (string, decimal)[] LineasDe(string caso) => caso switch
    {
        "DOR-01" => [("LIB-CONT", 2), ("PAP-A4", 3), ("MOU-INAL", 1)],
        "DOR-02" => [("TON-85A", 20), ("PAP-A4", 60), ("TEC-USB", 15)],
        "DOR-03" => [("MON-24", 1), ("SRV-INST", 2)],
        _ => [("LAP-14", 2), ("MON-24", 2), ("CAB-HDMI", 4)],
    };

    static (decimal, decimal, decimal) Montos(Pedido p) => (p.Subtotal, p.Iva, p.Total);

    [Fact]
    public async Task CA03_UltimoPED00003EnElLegado_ElPedidoRecibePED00004()
    {
        var doble = new Doble { UltimoNumero = 1 };
        doble.ReferenciasDelLegado.AddRange(["PED-00001", "PED-00003"]);

        var pedido = await doble.Servicio().CrearAsync(
            new PedidoSolicitado("8", null, [new LineaSolicitada("MON-24", 1)]));

        Assert.Equal("PED-00004", pedido.Valor!.Numero);
    }

    [Fact]
    public async Task CA03_UltimoPED00003EnElSistemaNuevo_ElPedidoRecibePED00004()
    {
        var doble = new Doble { UltimoNumero = 3 };
        doble.ReferenciasDelLegado.Add("PED-00001");

        var pedido = await doble.Servicio().CrearAsync(
            new PedidoSolicitado("8", null, [new LineaSolicitada("MON-24", 1)]));

        Assert.Equal("PED-00004", pedido.Valor!.Numero);
    }

    [Fact]
    public async Task CA03_UltimaCOT00002_LaCotizacionRecibeCOT00003()
    {
        var doble = new Doble { UltimoNumero = 2 };
        doble.ReferenciasDelLegado.Add("COT-00002");

        var numero = await new ServicioNumeracion(doble, doble).SiguienteAsync(TipoDocumento.Cotizacion);

        Assert.Equal("COT-00003", numero);
    }

    [Fact]
    public async Task CA04_ClienteMinorista_Mon24A21839ConIvaIncluido()
    {
        var pedido = await Crear("8", ("MON-24", 1));

        Assert.Equal(218.39m, Assert.Single(pedido.Lineas).Precio);
        Assert.True(pedido.PreciosConIva);
        Assert.Equal((189.90m, 28.49m, 218.39m), Montos(pedido));
    }

    [Fact]
    public async Task CA05_ClienteMayorista_Lap14A87975MasIva()
    {
        var pedido = await Crear("1", ("LAP-14", 1));

        Assert.Equal(879.75m, Assert.Single(pedido.Lineas).Precio);
        Assert.False(pedido.PreciosConIva);
        Assert.Equal((879.75m, 131.96m, 1011.71m), Montos(pedido));
    }

    [Fact]
    public async Task CA06_ClienteExento_Mon24A21839ConIvaCero()
    {
        var pedido = await Crear("4", ("MON-24", 1));

        Assert.Equal(218.39m, Assert.Single(pedido.Lineas).Precio);
        Assert.Equal((218.39m, 0.00m, 218.39m), Montos(pedido));
    }

    [Theory]
    [InlineData("8")] // con IVA incluido
    [InlineData("1")] // IVA aparte
    public async Task CA07_LineaDeTarifaCero_NoGeneraIva(string cliente)
    {
        var solo = await Crear(cliente, ("LIB-CONT", 2));
        var gravado = await Crear(cliente, ("MON-24", 1));
        var mezcla = await Crear(cliente, ("LIB-CONT", 2), ("MON-24", 1));

        Assert.Equal(0.00m, solo.Iva);
        Assert.Equal(gravado.Iva, mezcla.Iva);
    }

    [Fact]
    public async Task CA08_ClienteConCincoPorCiento_CadaLineaLoLleva()
    {
        var pedido = await Crear("2", ("TON-85A", 20), ("PAP-A4", 60));

        Assert.All(pedido.Lineas, l => Assert.Equal(0.05m, l.Descuento));
        Assert.Equal([784.70m, 279.87m], pedido.Lineas.Select(l => l.Importe));
    }

    [Theory]
    [InlineData(3, 10.00, 0.05, 28.50)]
    [InlineData(1, 10.01, 0.50, 5.01)] // 5,005 se redondea lejos de cero
    [InlineData(3, 0.335, 0, 1.01)]
    public void CA09_TotalDeLinea_CantidadPorPrecioPorUnoMenosDescuento(double cantidad, double precio,
        double descuento, double esperado)
    {
        var linea = new LineaCalculo((decimal)cantidad, (decimal)precio, 0.15m, (decimal)descuento);

        Assert.Equal((decimal)esperado, CalculadoraIva.TotalLinea(linea));
    }

    [Fact]
    public async Task CA10_LineasDeDor04_ElIvaSeRedondeaSobreLaSuma()
    {
        var pedido = await Crear("1", LineasDe("DOR-04"));

        Assert.Equal(327.11m, pedido.Iva);
    }

    [Fact]
    public async Task CA11_LineasDeDor01ConIvaIncluido_Iva408()
    {
        var pedido = await Crear("8", LineasDe("DOR-01"));

        Assert.Equal(4.08m, pedido.Iva);
    }

    [Theory]
    [InlineData("8", "DOR-01")]
    [InlineData("2", "DOR-02")]
    [InlineData("4", "DOR-03")]
    [InlineData("1", "DOR-04")]
    public async Task CA12_ElSubtotalEsElTotalMenosElIva(string cliente, string caso)
    {
        var pedido = await Crear(cliente, LineasDe(caso));

        Assert.Equal(pedido.Total - pedido.Iva, pedido.Subtotal);
    }

    [Theory]
    [InlineData("8", "DOR-01", 63.24, 4.08, 67.32)]
    [InlineData("2", "DOR-02", 1278.46, 191.77, 1470.23)]
    [InlineData("4", "DOR-03", 275.89, 0.00, 275.89)]
    [InlineData("1", "DOR-04", 2180.76, 327.11, 2507.87)]
    public async Task DOR01aDOR04_ElPedidoReproduceLosMontosDelLegado(string cliente, string caso, double subtotal,
        double iva, double total)
    {
        var pedido = await Crear(cliente, LineasDe(caso));

        Assert.Equal(((decimal)subtotal, (decimal)iva, (decimal)total), Montos(pedido));
    }

    static readonly (Producto, decimal)[] UnaLinea = [(Datos.Productos[0], 1m)];

    [Fact]
    public void CA13_SinCliente_SeRechaza()
    {
        var resultado = Pedido.Crear(null, "1", Datos.Hoy, null, UnaLinea);

        Assert.Equal("Falta el cliente", resultado.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CA13_SinSucursal_SeRechaza(string? sucursal)
    {
        var resultado = Pedido.Crear(Datos.Clientes[0], sucursal, Datos.Hoy, null, UnaLinea);

        Assert.Equal("Falta la sucursal", resultado.Error);
    }

    [Fact]
    public void CA13_SinFecha_SeRechaza()
    {
        var resultado = Pedido.Crear(Datos.Clientes[0], "1", null, null, UnaLinea);

        Assert.Equal("Falta la fecha", resultado.Error);
    }

    [Fact]
    public async Task CA13_ElPedidoLlevaSucursalFechaYEntrega()
    {
        var pedido = await Crear("8", ("MON-24", 1));

        Assert.Equal("1", pedido.Sucursal);
        Assert.Equal(Datos.Hoy, pedido.Fecha);
        Assert.Equal(Datos.Hoy, pedido.FechaEntrega);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
    }

    [Fact]
    public void CA13_LaSucursalPorDefectoEsLaPrimeraDelCliente()
    {
        var clientes = MapeoLegado.Clientes(
            [new FilaCliente { DebtorNo = 3, Name = "Con dos", SalesType = 1 }, new FilaCliente { DebtorNo = 4, Name = "Sin", SalesType = 1 }],
            [new FilaSucursal { BranchCode = 9, DebtorNo = 3 }, new FilaSucursal { BranchCode = 7, DebtorNo = 3 }],
            [new FilaLista { Id = 1, SalesType = "Minorista", TaxIncluded = true, Factor = 1 }],
            [], [], []);

        Assert.Equal(["7", null], clientes.Select(c => c.Sucursal));
    }
}
