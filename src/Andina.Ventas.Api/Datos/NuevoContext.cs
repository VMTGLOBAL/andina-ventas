using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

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

    protected override void OnModelCreating(ModelBuilder modelo) => modelo.Entity<Numeracion>(e =>
    {
        e.ToTable("numeracion").HasKey(x => x.Tipo);
        e.Property(x => x.Tipo).HasColumnName("tipo").ValueGeneratedNever();
        // Si dos documentos piden número a la vez, el segundo falla al guardar en lugar de repetirlo.
        e.Property(x => x.Ultimo).HasColumnName("ultimo").IsConcurrencyToken();
    });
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
