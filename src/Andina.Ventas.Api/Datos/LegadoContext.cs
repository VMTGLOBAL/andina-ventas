using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Andina.Ventas.Api.Datos;

/// Tablas de fa_legado. Solo lectura: no tiene migraciones y SaveChanges falla siempre.
public sealed partial class LegadoContext : DbContext
{
    const string SoloLectura = "El legado es de solo lectura";

    public LegadoContext(DbContextOptions<LegadoContext> opciones, string prefijo) : base(opciones)
    {
        if (!PrefijoValido().IsMatch(prefijo))
            throw new InvalidOperationException($"Legado:Prefijo inválido: {prefijo}");
        Prefijo = prefijo;
    }

    public string Prefijo { get; }

    public DbSet<FilaCliente> Clientes => Set<FilaCliente>();
    public DbSet<FilaSucursal> Sucursales => Set<FilaSucursal>();
    public DbSet<FilaLista> Listas => Set<FilaLista>();
    public DbSet<FilaEstadoCredito> EstadosCredito => Set<FilaEstadoCredito>();
    public DbSet<FilaProducto> Productos => Set<FilaProducto>();
    public DbSet<FilaPrecio> Precios => Set<FilaPrecio>();
    public DbSet<FilaTipoImpuesto> TiposImpuesto => Set<FilaTipoImpuesto>();
    public DbSet<FilaGrupoImpuesto> GruposImpuesto => Set<FilaGrupoImpuesto>();
    public DbSet<FilaTipoImpuestoProducto> TiposImpuestoProducto => Set<FilaTipoImpuestoProducto>();
    public DbSet<FilaExencion> Exenciones => Set<FilaExencion>();
    public DbSet<FilaFormatoNumero> FormatosNumero => Set<FilaFormatoNumero>();
    public DbSet<FilaTransaccion> Transacciones => Set<FilaTransaccion>();
    public DbSet<FilaPedidoLegado> Pedidos => Set<FilaPedidoLegado>();
    public DbSet<FilaUsuario> Usuarios => Set<FilaUsuario>();
    public DbSet<FilaRol> Roles => Set<FilaRol>();
    public DbSet<FilaPreferencia> Preferencias => Set<FilaPreferencia>();

    // CA-12: se corta antes de abrir la conexión.
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException(SoloLectura);

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException(SoloLectura);

    protected override void OnConfiguring(DbContextOptionsBuilder opciones) => opciones
        .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
        .ReplaceService<IModelCacheKeyFactory, ClaveModelo>();

    // CA-11
    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<FilaCliente>(e =>
        {
            e.ToTable($"{Prefijo}debtors_master").HasKey(x => x.DebtorNo);
            e.Property(x => x.DebtorNo).HasColumnName("debtor_no");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.SalesType).HasColumnName("sales_type");
            e.Property(x => x.CreditStatus).HasColumnName("credit_status");
            e.Property(x => x.Discount).HasColumnName("discount");
            e.Property(x => x.Inactive).HasColumnName("inactive");
        });
        modelo.Entity<FilaSucursal>(e =>
        {
            e.ToTable($"{Prefijo}cust_branch").HasKey(x => new { x.BranchCode, x.DebtorNo });
            e.Property(x => x.BranchCode).HasColumnName("branch_code");
            e.Property(x => x.DebtorNo).HasColumnName("debtor_no");
            e.Property(x => x.TaxGroupId).HasColumnName("tax_group_id");
            e.Property(x => x.BranchRef).HasColumnName("branch_ref");
            e.Property(x => x.Inactive).HasColumnName("inactive");
        });
        modelo.Entity<FilaLista>(e =>
        {
            e.ToTable($"{Prefijo}sales_types").HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SalesType).HasColumnName("sales_type");
            e.Property(x => x.TaxIncluded).HasColumnName("tax_included");
            e.Property(x => x.Factor).HasColumnName("factor");
        });
        modelo.Entity<FilaEstadoCredito>(e =>
        {
            e.ToTable($"{Prefijo}credit_status").HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DissallowInvoices).HasColumnName("dissallow_invoices");
        });
        modelo.Entity<FilaProducto>(e =>
        {
            e.ToTable($"{Prefijo}stock_master").HasKey(x => x.StockId);
            e.Property(x => x.StockId).HasColumnName("stock_id");
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.TaxTypeId).HasColumnName("tax_type_id");
            e.Property(x => x.Units).HasColumnName("units");
            e.Property(x => x.MbFlag).HasColumnName("mb_flag");
            e.Property(x => x.NoSale).HasColumnName("no_sale");
            e.Property(x => x.Inactive).HasColumnName("inactive");
        });
        modelo.Entity<FilaPrecio>(e =>
        {
            e.ToTable($"{Prefijo}prices").HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.StockId).HasColumnName("stock_id");
            e.Property(x => x.SalesTypeId).HasColumnName("sales_type_id");
            e.Property(x => x.Price).HasColumnName("price");
        });
        modelo.Entity<FilaTipoImpuesto>(e =>
        {
            e.ToTable($"{Prefijo}tax_types").HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Rate).HasColumnName("rate");
        });
        modelo.Entity<FilaGrupoImpuesto>(e =>
        {
            e.ToTable($"{Prefijo}tax_group_items").HasKey(x => new { x.TaxGroupId, x.TaxTypeId });
            e.Property(x => x.TaxGroupId).HasColumnName("tax_group_id");
            e.Property(x => x.TaxTypeId).HasColumnName("tax_type_id");
        });
        modelo.Entity<FilaTipoImpuestoProducto>(e =>
        {
            e.ToTable($"{Prefijo}item_tax_types").HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Exempt).HasColumnName("exempt");
        });
        modelo.Entity<FilaExencion>(e =>
        {
            e.ToTable($"{Prefijo}item_tax_type_exemptions").HasKey(x => new { x.ItemTaxTypeId, x.TaxTypeId });
            e.Property(x => x.ItemTaxTypeId).HasColumnName("item_tax_type_id");
            e.Property(x => x.TaxTypeId).HasColumnName("tax_type_id");
        });
        modelo.Entity<FilaFormatoNumero>(e =>
        {
            e.ToTable($"{Prefijo}reflines").HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TransType).HasColumnName("trans_type");
            e.Property(x => x.Prefix).HasColumnName("prefix");
            e.Property(x => x.Pattern).HasColumnName("pattern");
            e.Property(x => x.Default).HasColumnName("default");
            e.Property(x => x.Inactive).HasColumnName("inactive");
        });
        modelo.Entity<FilaTransaccion>(e =>
        {
            e.ToTable($"{Prefijo}debtor_trans").HasKey(x => new { x.Type, x.TransNo });
            e.Property(x => x.TransNo).HasColumnName("trans_no");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Reference).HasColumnName("reference");
        });
        modelo.Entity<FilaPedidoLegado>(e =>
        {
            e.ToTable($"{Prefijo}sales_orders").HasKey(x => new { x.TransType, x.OrderNo });
            e.Property(x => x.OrderNo).HasColumnName("order_no");
            e.Property(x => x.TransType).HasColumnName("trans_type");
            e.Property(x => x.Reference).HasColumnName("reference");
        });
        modelo.Entity<FilaUsuario>(e =>
        {
            e.ToTable($"{Prefijo}users").HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Password).HasColumnName("password");
            e.Property(x => x.RealName).HasColumnName("real_name");
            e.Property(x => x.RoleId).HasColumnName("role_id");
            e.Property(x => x.Inactive).HasColumnName("inactive");
        });
        modelo.Entity<FilaPreferencia>(e =>
        {
            e.ToTable($"{Prefijo}sys_prefs").HasKey(x => x.Name);
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Value).HasColumnName("value");
        });
        modelo.Entity<FilaRol>(e =>
        {
            e.ToTable($"{Prefijo}security_roles").HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Role).HasColumnName("role");
            e.Property(x => x.Sections).HasColumnName("sections");
            e.Property(x => x.Areas).HasColumnName("areas");
            e.Property(x => x.Inactive).HasColumnName("inactive");
        });
    }

    [GeneratedRegex("^[A-Za-z0-9_]*$")]
    private static partial Regex PrefijoValido();

    /// EF guarda un modelo por clase; con prefijo configurable hace falta uno por prefijo.
    sealed class ClaveModelo : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime) =>
            (context.GetType(), ((LegadoContext)context).Prefijo, designTime);
    }
}
