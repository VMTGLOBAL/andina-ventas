using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Andina.Ventas.Api.Datos;

/// Último número dado por el sistema nuevo para cada tipo de documento.
public sealed class Numeracion
{
    public TipoDocumento Tipo { get; set; }
    public int Ultimo { get; set; }
}

/// Esquema propio, andina_nuevo, con sus migraciones. Los maestros no se copian aquí.
public sealed class NuevoContext(DbContextOptions<NuevoContext> opciones) : DbContext(opciones)
{
    public DbSet<Numeracion> Numeraciones => Set<Numeracion>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<Entrega> Entregas => Set<Entrega>();
    public DbSet<Factura> Facturas => Set<Factura>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Numeracion>(e =>
        {
            e.ToTable("numeracion").HasKey(x => x.Tipo);
            e.Property(x => x.Tipo).HasColumnName("tipo").ValueGeneratedNever();
            // Si dos documentos piden número a la vez, el segundo falla al guardar en lugar de repetirlo.
            e.Property(x => x.Ultimo).HasColumnName("ultimo").IsConcurrencyToken();
        });
        modelo.Entity<Pedido>(ConfigurarPedido);
        modelo.Entity<Entrega>(ConfigurarEntrega);
        modelo.Entity<Factura>(ConfigurarFactura);
    }

    static void ConfigurarFactura(EntityTypeBuilder<Factura> e)
    {
        e.ToTable("facturas").HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(30);
        e.HasIndex(x => x.Numero).IsUnique();
        // Solo hay factura completa: un pedido no puede tener dos.
        e.Property(x => x.PedidoId).HasColumnName("pedido_id");
        e.HasOne<Pedido>().WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => x.PedidoId).IsUnique();
        e.Property(x => x.Pedido).HasColumnName("pedido").HasMaxLength(30);
        e.Property(x => x.Cliente).HasColumnName("cliente").HasMaxLength(11);
        e.Property(x => x.NombreCliente).HasColumnName("nombre_cliente").HasMaxLength(100);
        e.Property(x => x.Fecha).HasColumnName("fecha");
        e.Property(x => x.PreciosConIva).HasColumnName("precios_con_iva");
        e.Property(x => x.Subtotal).HasColumnName("subtotal").HasPrecision(18, 2);
        e.Property(x => x.Iva).HasColumnName("iva").HasPrecision(18, 2);
        e.Property(x => x.Total).HasColumnName("total").HasPrecision(18, 2);

        e.OwnsMany(x => x.Lineas, l =>
        {
            l.ToTable("factura_lineas");
            l.WithOwner().HasForeignKey("FacturaId");
            l.Property<int>("FacturaId").HasColumnName("factura_id");
            l.HasKey("FacturaId", nameof(LineaFactura.Orden));
            l.Property(x => x.Orden).HasColumnName("orden").ValueGeneratedNever();
            l.Property(x => x.Producto).HasColumnName("producto").HasMaxLength(20);
            l.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(200);
            l.Property(x => x.Cantidad).HasColumnName("cantidad").HasPrecision(18, 4);
            l.Property(x => x.Precio).HasColumnName("precio").HasPrecision(18, 4);
            l.Property(x => x.Descuento).HasColumnName("descuento").HasPrecision(9, 6);
            l.Property(x => x.TarifaIva).HasColumnName("tarifa_iva").HasPrecision(9, 6);
            l.Property(x => x.Importe).HasColumnName("importe").HasPrecision(18, 2);
        });
    }

    static void ConfigurarEntrega(EntityTypeBuilder<Entrega> e)
    {
        e.ToTable("entregas").HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(30);
        e.HasIndex(x => x.Numero).IsUnique();
        // Solo hay entrega completa: un pedido no puede tener dos.
        e.Property(x => x.PedidoId).HasColumnName("pedido_id");
        e.HasOne<Pedido>().WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => x.PedidoId).IsUnique();
        e.Property(x => x.Pedido).HasColumnName("pedido").HasMaxLength(30);
        e.Property(x => x.Fecha).HasColumnName("fecha");
        e.Property(x => x.Subtotal).HasColumnName("subtotal").HasPrecision(18, 2);
        e.Property(x => x.Iva).HasColumnName("iva").HasPrecision(18, 2);
        e.Property(x => x.Total).HasColumnName("total").HasPrecision(18, 2);

        e.OwnsMany(x => x.Lineas, l =>
        {
            l.ToTable("entrega_lineas");
            l.WithOwner().HasForeignKey("EntregaId");
            l.Property<int>("EntregaId").HasColumnName("entrega_id");
            l.HasKey("EntregaId", nameof(LineaEntrega.Orden));
            l.Property(x => x.Orden).HasColumnName("orden").ValueGeneratedNever();
            l.Property(x => x.Producto).HasColumnName("producto").HasMaxLength(20);
            l.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(200);
            l.Property(x => x.Cantidad).HasColumnName("cantidad").HasPrecision(18, 4);
            l.Property(x => x.Precio).HasColumnName("precio").HasPrecision(18, 4);
            l.Property(x => x.Descuento).HasColumnName("descuento").HasPrecision(9, 6);
            l.Property(x => x.Importe).HasColumnName("importe").HasPrecision(18, 2);
        });
    }

    static void ConfigurarPedido(EntityTypeBuilder<Pedido> e)
    {
        e.ToTable("pedidos").HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(30);
        e.HasIndex(x => x.Numero).IsUnique();
        e.Property(x => x.Cliente).HasColumnName("cliente").HasMaxLength(11);
        e.Property(x => x.NombreCliente).HasColumnName("nombre_cliente").HasMaxLength(100);
        e.Property(x => x.Sucursal).HasColumnName("sucursal").HasMaxLength(11);
        e.Property(x => x.Fecha).HasColumnName("fecha");
        e.Property(x => x.FechaEntrega).HasColumnName("fecha_entrega");
        e.Property(x => x.PreciosConIva).HasColumnName("precios_con_iva");
        e.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(12);
        e.Property(x => x.Subtotal).HasColumnName("subtotal").HasPrecision(18, 2);
        e.Property(x => x.Iva).HasColumnName("iva").HasPrecision(18, 2);
        e.Property(x => x.Total).HasColumnName("total").HasPrecision(18, 2);
        e.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();

        e.OwnsMany(x => x.Lineas, l =>
        {
            l.ToTable("pedido_lineas");
            l.WithOwner().HasForeignKey("PedidoId");
            l.Property<int>("PedidoId").HasColumnName("pedido_id");
            l.HasKey("PedidoId", nameof(LineaPedido.Orden));
            l.Property(x => x.Orden).HasColumnName("orden").ValueGeneratedNever();
            l.Property(x => x.Producto).HasColumnName("producto").HasMaxLength(20);
            l.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(200);
            l.Property(x => x.Cantidad).HasColumnName("cantidad").HasPrecision(18, 4);
            l.Property(x => x.Precio).HasColumnName("precio").HasPrecision(18, 4);
            l.Property(x => x.Descuento).HasColumnName("descuento").HasPrecision(9, 6);
            l.Property(x => x.TarifaIva).HasColumnName("tarifa_iva").HasPrecision(9, 6);
            l.Property(x => x.Importe).HasColumnName("importe").HasPrecision(18, 2);
        });
    }
}

/// Solo para dotnet ef: arma el modelo sin conectarse.
public sealed class NuevoContextDiseno : IDesignTimeDbContextFactory<NuevoContext>
{
    public NuevoContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<NuevoContext>()
        .UseMySql("Server=127.0.0.1;Database=andina_nuevo", new MariaDbServerVersion(new Version(10, 4, 32)))
        .Options);
}

public sealed class ContadorDocumentos(NuevoContext nuevo) : IContadorDocumentos
{
    public async Task<int> UltimoAsync(TipoDocumento tipo, CancellationToken ct = default) =>
        (await nuevo.Numeraciones.FindAsync([tipo], ct))?.Ultimo ?? 0;

    public async Task AnotarAsync(TipoDocumento tipo, int numero, CancellationToken ct = default)
    {
        var fila = await nuevo.Numeraciones.FindAsync([tipo], ct)
            ?? nuevo.Numeraciones.Add(new Numeracion { Tipo = tipo }).Entity;
        fila.Ultimo = numero;
    }
}
