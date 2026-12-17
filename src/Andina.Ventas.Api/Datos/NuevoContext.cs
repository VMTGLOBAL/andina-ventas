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
    public DbSet<FilaClave> Claves => Set<FilaClave>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<FilaClave>(e =>
        {
            e.ToTable("clave_usuario").HasKey(x => x.Usuario);
            e.Property(x => x.Usuario).HasColumnName("usuario").HasMaxLength(60);
            e.Property(x => x.Hash).HasColumnName("hash").HasMaxLength(256);
            e.Property(x => x.HuellaLegado).HasColumnName("huella_legado").HasMaxLength(256);
        });

        modelo.Entity<Numeracion>(e =>
        {
            e.ToTable("numeracion").HasKey(x => x.Tipo);
            e.Property(x => x.Tipo).HasColumnName("tipo").ValueGeneratedNever();
            // Si dos documentos piden número a la vez, el segundo falla al guardar en lugar de repetirlo.
            e.Property(x => x.Ultimo).HasColumnName("ultimo").IsConcurrencyToken();
        });

        modelo.Entity<Pedido>(e =>
        {
            e.ToTable("pedido").HasKey(x => x.Numero);
            e.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(40);
            e.Property(x => x.Cliente).HasColumnName("cliente").HasMaxLength(20);
            e.Property(x => x.NombreCliente).HasColumnName("nombre_cliente").HasMaxLength(200);
            e.Property(x => x.Sucursal).HasColumnName("sucursal").HasMaxLength(20);
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.FechaEntrega).HasColumnName("fecha_entrega");
            e.Property(x => x.Estado).HasColumnName("estado");
            e.Property(x => x.IvaIncluido).HasColumnName("iva_incluido");
            e.Property(x => x.Exento).HasColumnName("exento");
            e.Property(x => x.SumaLineas).HasColumnName("suma_lineas").HasPrecision(18, 2);
            e.Property(x => x.Subtotal).HasColumnName("subtotal").HasPrecision(18, 2);
            e.Property(x => x.Iva).HasColumnName("iva").HasPrecision(18, 2);
            e.Property(x => x.Total).HasColumnName("total").HasPrecision(18, 2);
            e.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
            e.OwnsMany(x => x.Lineas, l => Lineas(l, "pedido_linea", "pedido"));
        });

        modelo.Entity<Entrega>(e =>
        {
            e.ToTable("entrega").HasKey(x => x.Numero);
            e.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(40);
            e.Property(x => x.Pedido).HasColumnName("pedido").HasMaxLength(40);
            // La entrega es del pedido completo: como mucho una por pedido, aunque lleguen dos a la vez.
            e.HasOne<Pedido>().WithOne().HasForeignKey<Entrega>(x => x.Pedido).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.IvaIncluido).HasColumnName("iva_incluido");
            e.Property(x => x.SumaLineas).HasColumnName("suma_lineas").HasPrecision(18, 2);
            e.Property(x => x.Subtotal).HasColumnName("subtotal").HasPrecision(18, 2);
            e.Property(x => x.Iva).HasColumnName("iva").HasPrecision(18, 2);
            e.Property(x => x.Total).HasColumnName("total").HasPrecision(18, 2);
            e.OwnsMany(x => x.Lineas, l => Lineas(l, "entrega_linea", "entrega"));
        });

        modelo.Entity<Factura>(e =>
        {
            e.ToTable("factura").HasKey(x => x.Numero);
            e.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(40);
            e.Property(x => x.Pedido).HasColumnName("pedido").HasMaxLength(40);
            e.Property(x => x.Entrega).HasColumnName("entrega").HasMaxLength(40);
            // Se factura el pedido completo: como mucho una factura por pedido y por entrega.
            e.HasOne<Pedido>().WithOne().HasForeignKey<Factura>(x => x.Pedido).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Entrega>().WithOne().HasForeignKey<Factura>(x => x.Entrega).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Cliente).HasColumnName("cliente").HasMaxLength(20);
            e.Property(x => x.NombreCliente).HasColumnName("nombre_cliente").HasMaxLength(200);
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.IvaIncluido).HasColumnName("iva_incluido");
            e.Property(x => x.SumaLineas).HasColumnName("suma_lineas").HasPrecision(18, 2);
            e.Property(x => x.Subtotal).HasColumnName("subtotal").HasPrecision(18, 2);
            e.Property(x => x.Iva).HasColumnName("iva").HasPrecision(18, 2);
            e.Property(x => x.Total).HasColumnName("total").HasPrecision(18, 2);
            e.OwnsMany(x => x.Lineas, l => Lineas(l, "factura_linea", "factura"));
        });
    }

    /// Las líneas tienen la misma forma en todos los documentos.
    static void Lineas<TDocumento>(OwnedNavigationBuilder<TDocumento, LineaDocumento> l, string tabla, string documento)
        where TDocumento : class
    {
        l.ToTable(tabla);
        l.WithOwner().HasForeignKey("Documento");
        l.Property<string>("Documento").HasColumnName(documento).HasMaxLength(40);
        l.Property<int>("Id").HasColumnName("id").ValueGeneratedOnAdd();
        l.HasKey("Id");
        l.Property(x => x.Producto).HasColumnName("producto").HasMaxLength(20);
        l.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(200);
        l.Property(x => x.Unidad).HasColumnName("unidad").HasMaxLength(20);
        l.Property(x => x.Cantidad).HasColumnName("cantidad").HasPrecision(18, 4);
        l.Property(x => x.Precio).HasColumnName("precio").HasPrecision(18, 2);
        l.Property(x => x.Descuento).HasColumnName("descuento").HasPrecision(9, 4);
        l.Property(x => x.TarifaIva).HasColumnName("tarifa_iva").HasPrecision(9, 4);
        l.Property(x => x.Importe).HasColumnName("importe").HasPrecision(18, 2);
    }
}

/// Solo para dotnet ef: arma el modelo sin conectarse.
public sealed class NuevoContextDiseno : IDesignTimeDbContextFactory<NuevoContext>
{
    public NuevoContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<NuevoContext>()
        .UseMySql("Server=127.0.0.1;Database=andina_nuevo", new MariaDbServerVersion(new Version(10, 4, 32)))
        .Options);
}

public sealed class RepositorioPedidos(NuevoContext nuevo) : IRepositorioPedidos
{
    // El contador anotado está en el mismo contexto: se confirma con el pedido, en una sola transacción.
    public async Task GuardarAsync(Pedido pedido, CancellationToken ct = default)
    {
        nuevo.Pedidos.Add(pedido);
        await nuevo.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Pedido>> TodosAsync(CancellationToken ct = default) =>
        await nuevo.Pedidos.AsNoTracking().ToListAsync(ct);

    // Con seguimiento: entregar y facturar le cambian el estado.
    public Task<Pedido?> BuscarAsync(string numero, CancellationToken ct = default) =>
        nuevo.Pedidos.FirstOrDefaultAsync(p => p.Numero == numero, ct);
}

public sealed class RepositorioEntregas(NuevoContext nuevo) : IRepositorioEntregas
{
    public void Agregar(Entrega entrega) => nuevo.Entregas.Add(entrega);

    // El pedido y el contador están en el mismo contexto: se confirman en la misma transacción.
    public Task GuardarAsync(CancellationToken ct = default) => nuevo.SaveChangesAsync(ct);

    public Task<Entrega?> DelPedidoAsync(string pedido, CancellationToken ct = default) =>
        nuevo.Entregas.FirstOrDefaultAsync(e => e.Pedido == pedido, ct);
}

public sealed class RepositorioFacturas(NuevoContext nuevo) : IRepositorioFacturas
{
    // La entrega, el pedido y los contadores están en el mismo contexto: un SaveChanges, una transacción.
    public async Task GuardarAsync(Factura factura, CancellationToken ct = default)
    {
        nuevo.Facturas.Add(factura);
        await nuevo.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Factura>> TodasAsync(CancellationToken ct = default) =>
        await nuevo.Facturas.AsNoTracking().ToListAsync(ct);

    public Task<Factura?> BuscarAsync(string numero, CancellationToken ct = default) =>
        nuevo.Facturas.AsNoTracking().FirstOrDefaultAsync(f => f.Numero == numero, ct);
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
