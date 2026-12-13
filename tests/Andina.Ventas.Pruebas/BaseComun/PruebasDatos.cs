using System.Data.Common;
using Andina.Ventas.Api.Datos;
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

        Assert.Equal(
            ["entrega_lineas", "entregas", "factura_lineas", "facturas", "numeracion", "pedido_lineas", "pedidos"],
            Tablas(contexto).Order(StringComparer.Ordinal));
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
            [], [], [new FilaTipoImpuestoProducto { Id = 1 }], [], [new FilaTipoImpuesto { Id = 1, Rate = 15 }]);

        Assert.Equal("Cable 2\" 'pro'", Assert.Single(productos).Descripcion);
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
            [new FilaLista { Id = 1, SalesType = "Minorista", TaxIncluded = true, Factor = 1 }],
            [
                new FilaTipoImpuestoProducto { Id = 1 },
                new FilaTipoImpuestoProducto { Id = 2, Exempt = true },
                new FilaTipoImpuestoProducto { Id = 3 },
            ],
            [new FilaExencion { ItemTaxTypeId = 3, TaxTypeId = 1 }],
            [new FilaTipoImpuesto { Id = 1, Rate = 15 }]);

        Assert.Equal([0m, 0.15m, 0m], productos.Select(p => p.TarifaIva)); // EXCEPTUADO, GRAVADO, MARCADO
        var precio = Assert.Single(productos.Single(p => p.Codigo == "GRAVADO").Precios);
        Assert.Equal((11.5m, true), (precio.Valor, precio.IncluyeIva));
    }
}
