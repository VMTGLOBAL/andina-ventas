using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Andina.Ventas.Api.Datos;

/// Las facturas del sistema nuevo, en andina_nuevo.
public sealed class RepositorioFacturas(NuevoContext nuevo) : IRepositorioFacturas
{
    // CA-01 y CA-02: un solo SaveChanges, que es una sola transacción sobre andina_nuevo.
    public async Task GuardarAsync(Factura factura, Entrega? entregaNueva, CancellationToken ct = default)
    {
        if (entregaNueva is not null) nuevo.Entregas.Add(entregaNueva);
        nuevo.Facturas.Add(factura);
        await nuevo.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Factura>> TodasAsync(CancellationToken ct = default) =>
        await nuevo.Facturas.AsNoTracking().ToListAsync(ct);

    public Task<Factura?> BuscarAsync(string numero, CancellationToken ct = default) =>
        nuevo.Facturas.AsNoTracking().FirstOrDefaultAsync(f => f.Numero == numero, ct);
}
