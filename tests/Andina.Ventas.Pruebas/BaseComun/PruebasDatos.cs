using System.Data.Common;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Andina.Ventas.Pruebas.BaseComun;

/// Arman el modelo de EF Core sin conectarse a ninguna base.
public class PruebasDatos
{
    sealed class Espia : DbConnectionInterceptor
    {
        public int Aperturas { get; private set; }

        public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData,
            InterceptionResult result)
        {
            Aperturas++;
            return InterceptionResult.Suppress();
        }

        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection,
            ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            Aperturas++;
            return ValueTask.FromResult(InterceptionResult.Suppress());
        }
    }

    static readonly MySqlServerVersion Version = new(new Version(8, 0, 36));

    static LegadoContext Legado(string prefijo, params IInterceptor[] interceptores) =>
        new(new DbContextOptionsBuilder<LegadoContext>()
            .UseMySql("Server=no-existe;Database=fa_legado", Version)
            .AddInterceptors(interceptores)
            .Options, prefijo);

    static string[] Tablas(DbContext contexto) =>
        [.. contexto.Model.GetEntityTypes().Select(t => t.GetTableName()!)];

    [Theory]
    [InlineData("0_")]
    [InlineData("1_")]
    public void CA11_LasEntidadesDelLegadoUsanElPrefijo(string prefijo)
    {
        using var contexto = Legado(prefijo);
        var tablas = Tablas(contexto);

        Assert.Contains($"{prefijo}debtors_master", tablas);
        Assert.Contains($"{prefijo}stock_master", tablas);
        Assert.Contains($"{prefijo}prices", tablas);
        Assert.Contains($"{prefijo}cust_branch", tablas);
        Assert.All(tablas, t => Assert.StartsWith(prefijo, t));
    }

    [Theory]
    [InlineData("0_; DROP")]
    [InlineData("a`b")]
    public void CA11_UnPrefijoInvalidoSeRechaza(string prefijo) =>
        Assert.Throws<InvalidOperationException>(() => Legado(prefijo));

    [Fact]
    public async Task CA12_SaveChangesSobreElLegado_FallaSinTocarLaBase()
    {
        var espia = new Espia();
        using var contexto = Legado("0_", espia);
        var cliente = new FilaCliente { DebtorNo = 1, Name = "Antes" };
        contexto.Attach(cliente);
        cliente.Name = "Después";
        contexto.Entry(cliente).State = EntityState.Modified;

        var sincrono = Assert.Throws<InvalidOperationException>(() => contexto.SaveChanges());
        var asincrono = await Assert.ThrowsAsync<InvalidOperationException>(() => contexto.SaveChangesAsync());
        Assert.Throws<InvalidOperationException>(() => contexto.SaveChanges(acceptAllChangesOnSuccess: false));

        Assert.Equal("El legado es de solo lectura", sincrono.Message);
        Assert.Equal("El legado es de solo lectura", asincrono.Message);
        Assert.Equal(0, espia.Aperturas);
    }

    [Fact]
    public void CA12_LasConsultasDelLegadoNoRastreanEntidades()
    {
        using var contexto = Legado("0_");

        Assert.Equal(QueryTrackingBehavior.NoTracking, contexto.ChangeTracker.QueryTrackingBehavior);
    }

    [Fact]
    public void CA09_ElEsquemaNuevoNoCopiaLosMaestros()
    {
        using var contexto = new NuevoContext(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", Version)
            .Options);

        Assert.Equal(["clave_usuario", "entrega", "entrega_linea", "factura", "factura_linea", "numeracion", "pedido", "pedido_linea"],
            Tablas(contexto).Order());
        Assert.Contains(contexto.Database.GetMigrations(), m => m.EndsWith("_Inicial"));
    }

    [Fact]
    public void CA10_NombreConEntidadesHtml_SeLeeComoTextoPlano()
    {
        var clientes = MapeoLegado.Clientes(
            [new FilaCliente { DebtorNo = 3, Name = "Ferretería &amp; Pinturas", SalesType = 1, CreditStatus = 1 }],
            [new FilaSucursal { BranchCode = 3, DebtorNo = 3, TaxGroupId = 1 }],
            [new FilaLista { Id = 1, SalesType = "Minorista", TaxIncluded = true, Factor = 1 }],
            [new FilaEstadoCredito { Id = 1 }],
            [new FilaGrupoImpuesto { TaxGroupId = 1, TaxTypeId = 1 }],
            [new FilaTipoImpuesto { Id = 1, Rate = 15 }]);

        Assert.Equal("Ferretería & Pinturas", Assert.Single(clientes).Nombre);
    }

    [Fact]
    public void CA10_DescripcionConEntidadesHtml_SeLeeComoTextoPlano()
    {
        var productos = MapeoLegado.Productos(
            [new FilaProducto { StockId = "X", Description = "Cable 2&quot; &#039;pro&#039;", TaxTypeId = 1 }],
            [], [new FilaTipoImpuestoProducto { Id = 1 }], [], [new FilaTipoImpuesto { Id = 1, Rate = 15 }]);

        Assert.Equal("Cable 2\" 'pro'", Assert.Single(productos).Descripcion);
    }

    [Theory]
    [InlineData(typeof(FilaCliente), "inactive")]
    [InlineData(typeof(FilaSucursal), "inactive")]
    [InlineData(typeof(FilaSucursal), "branch_ref")]
    [InlineData(typeof(FilaProducto), "inactive")]
    [InlineData(typeof(FilaProducto), "no_sale")]
    [InlineData(typeof(FilaProducto), "mb_flag")]
    [InlineData(typeof(FilaProducto), "units")]
    public void CA09_SeLeenLasColumnasDelLegado(Type fila, string columna)
    {
        using var contexto = Legado("0_");

        Assert.Contains(columna, contexto.Model.FindEntityType(fila)!.GetProperties().Select(p => p.GetColumnName()));
    }

    static IReadOnlyList<Cliente> Clientes(FilaCliente[] clientes, params FilaSucursal[] sucursales) =>
        MapeoLegado.Clientes(
            clientes,
            sucursales,
            [new FilaLista { Id = 1, SalesType = "Minorista", TaxIncluded = true, Factor = 1 }],
            [new FilaEstadoCredito { Id = 1 }],
            [new FilaGrupoImpuesto { TaxGroupId = 1, TaxTypeId = 1 }, new FilaGrupoImpuesto { TaxGroupId = 2, TaxTypeId = 2 }],
            [new FilaTipoImpuesto { Id = 1, Rate = 15 }, new FilaTipoImpuesto { Id = 2, Rate = 0 }]);

    static FilaCliente FilaDeCliente(int numero, bool inactivo = false) =>
        new() { DebtorNo = numero, Name = $"Cliente {numero}", SalesType = 1, CreditStatus = 1, Inactive = inactivo };

    // El grupo 1 lleva IVA y el 2 es el exento.
    static FilaSucursal Sucursal(int codigo, string referencia, int grupo, int cliente = 1, bool inactiva = false) =>
        new() { BranchCode = codigo, DebtorNo = cliente, BranchRef = referencia, TaxGroupId = grupo, Inactive = inactiva };

    static IReadOnlyList<Producto> Productos(params FilaProducto[] productos) =>
        MapeoLegado.Productos(productos, [], [new FilaTipoImpuestoProducto { Id = 1 }], [],
            [new FilaTipoImpuesto { Id = 1, Rate = 15 }]);

    static FilaProducto FilaDeProducto(string codigo, string tipo = "B", bool inactivo = false, bool noSeVende = false) =>
        new() { StockId = codigo, Description = codigo, Units = "und", TaxTypeId = 1, MbFlag = tipo, Inactive = inactivo, NoSale = noSeVende };

    [Fact]
    public void CA10_LaUnidadSeLeeComoTextoPlano()
    {
        var fila = FilaDeProducto("X");
        fila.Units = "m&sup2;";

        Assert.Equal("m²", Assert.Single(Productos(fila)).Unidad);
    }

    [Theory]
    [InlineData(1, 2, true)]
    [InlineData(2, 1, false)]
    public void CA22_SinIndicarSucursal_SeUsaLaPrimeraPorBranchRef(int grupoNorte, int grupoCentro, bool exento)
    {
        // Por código la primera sería «Norte»; por branch_ref es «Centro».
        var cliente = Assert.Single(Clientes([FilaDeCliente(1)],
            Sucursal(1, "Norte", grupoNorte), Sucursal(2, "Centro", grupoCentro)));

        Assert.Equal("2", cliente.SucursalPara(null).Valor!.Codigo);
        Assert.Equal(exento, cliente.Exento);
    }

    [Fact]
    public void CA23_SoloElDocumentoDeLaSucursalExentaNoLlevaIva()
    {
        var cliente = Assert.Single(Clientes([FilaDeCliente(1)], Sucursal(1, "A", 1), Sucursal(2, "B", 2)));
        LineaCalculo[] lineas = [new(1, 100.00m, 0m, 0.15m)];

        Totales Documento(string sucursal) =>
            CalculadoraIva.Calcular(lineas, listaIncluyeIva: false, cliente.SucursalPara(sucursal).Valor!.Exenta);

        Assert.Equal(15.00m, Documento("1").Iva);
        Assert.Equal(0.00m, Documento("2").Iva);
    }

    [Fact]
    public void CA24_UnClienteInactivo_NoAparece()
    {
        var clientes = Clientes([FilaDeCliente(1), FilaDeCliente(2, inactivo: true)],
            Sucursal(1, "A", 1), Sucursal(2, "B", 1, cliente: 2));

        Assert.Equal("1", Assert.Single(clientes).Codigo);
    }

    [Fact]
    public void CA24_UnaSucursalInactiva_NoSeUsaNiSeAcepta()
    {
        var cliente = Assert.Single(Clientes([FilaDeCliente(1)],
            Sucursal(1, "A", 2, inactiva: true), Sucursal(2, "B", 1)));

        var inactiva = cliente.SucursalPara("1");

        Assert.False(inactiva.Exito);
        Assert.Equal("La sucursal no existe", inactiva.Error);
        Assert.Equal("2", cliente.SucursalPara(null).Valor!.Codigo);
        Assert.False(cliente.Exento);
    }

    [Fact]
    public void CA24_ProductosInactivosNoVendiblesYActivosFijos_NoAparecen()
    {
        var productos = Productos(
            FilaDeProducto("BIEN"), FilaDeProducto("SERVICIO", tipo: "D"), FilaDeProducto("FABRICADO", tipo: "M"),
            FilaDeProducto("INACTIVO", inactivo: true), FilaDeProducto("NO-SE-VENDE", noSeVende: true),
            FilaDeProducto("ACTIVO-FIJO", tipo: "F"));

        Assert.Equal(["BIEN", "FABRICADO", "SERVICIO"], productos.Select(p => p.Codigo));
    }

    [Fact]
    public void CA04_CA08_ElClienteLeeSuExencionYSuBloqueo()
    {
        var clientes = MapeoLegado.Clientes(
            [
                new FilaCliente { DebtorNo = 4, Name = "Exento", SalesType = 1, CreditStatus = 1, Discount = 0 },
                new FilaCliente { DebtorNo = 5, Name = "Moroso", SalesType = 2, CreditStatus = 3, Discount = 0.05 },
            ],
            [
                new FilaSucursal { BranchCode = 4, DebtorNo = 4, TaxGroupId = 2 },
                new FilaSucursal { BranchCode = 5, DebtorNo = 5, TaxGroupId = 1 },
            ],
            [
                new FilaLista { Id = 1, SalesType = "Minorista", TaxIncluded = true, Factor = 1 },
                new FilaLista { Id = 2, SalesType = "Mayorista", Factor = 0.9 },
            ],
            [new FilaEstadoCredito { Id = 1 }, new FilaEstadoCredito { Id = 3, DissallowInvoices = true }],
            [new FilaGrupoImpuesto { TaxGroupId = 1, TaxTypeId = 1 }, new FilaGrupoImpuesto { TaxGroupId = 2, TaxTypeId = 2 }],
            [new FilaTipoImpuesto { Id = 1, Rate = 15 }, new FilaTipoImpuesto { Id = 2, Rate = 0 }]);

        Assert.Collection(clientes,
            c => { Assert.True(c.Exento); Assert.False(c.Bloqueado); Assert.Equal("Minorista", c.Lista.Nombre); },
            c => { Assert.False(c.Exento); Assert.True(c.Bloqueado); Assert.Equal(0.05m, c.Descuento); Assert.Equal(0.9m, c.Lista.Factor); });
    }

    [Fact]
    public void CA03_LosProductosMarcadosExentosLlevanTarifaCero()
    {
        var productos = MapeoLegado.Productos(
            [
                new FilaProducto { StockId = "GRAVADO", Description = "a", TaxTypeId = 1 },
                new FilaProducto { StockId = "MARCADO", Description = "b", TaxTypeId = 2 },
                new FilaProducto { StockId = "EXCEPTUADO", Description = "c", TaxTypeId = 3 },
            ],
            [new FilaPrecio { Id = 1, StockId = "GRAVADO", SalesTypeId = 1, Price = 11.5 }],
            [
                new FilaTipoImpuestoProducto { Id = 1 },
                new FilaTipoImpuestoProducto { Id = 2, Exempt = true },
                new FilaTipoImpuestoProducto { Id = 3 },
            ],
            [new FilaExencion { ItemTaxTypeId = 3, TaxTypeId = 1 }],
            [new FilaTipoImpuesto { Id = 1, Rate = 15 }]);

        Assert.Equal([0m, 0.15m, 0m], productos.Select(p => p.TarifaIva)); // EXCEPTUADO, GRAVADO, MARCADO
        var precio = Assert.Single(productos.Single(p => p.Codigo == "GRAVADO").Precios);
        Assert.Equal(11.5m, precio.Valor);
    }

    [Fact]
    public void CA37_SoloLosServiciosNoSonDeInventario()
    {
        var productos = MapeoLegado.Productos(
            [
                new FilaProducto { StockId = "A", Description = "a", TaxTypeId = 1, MbFlag = "B" },
                new FilaProducto { StockId = "B", Description = "b", TaxTypeId = 1, MbFlag = "D" },
                new FilaProducto { StockId = "C", Description = "c", TaxTypeId = 1, MbFlag = "M" },
            ], [], [], [], []);

        Assert.Equal([true, false, true], productos.Select(p => p.DeInventario));
    }

    [Fact]
    public void CA38_LasPreferenciasDeVentaSalenDeSysPrefs()
    {
        var preferencias = MapeoLegado.Preferencias(
            [
                new FilaPreferencia { Name = "allow_negative_prices", Value = "1" },
                new FilaPreferencia { Name = "default_delivery_required", Value = "3" },
            ]);

        Assert.Equal(new PreferenciasVenta(PreciosNegativos: true, DiasEntrega: 3), preferencias);
    }
}
