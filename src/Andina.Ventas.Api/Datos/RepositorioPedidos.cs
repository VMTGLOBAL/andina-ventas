using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Andina.Ventas.Api.Datos;

/// Los pedidos del sistema nuevo, en andina_nuevo.
public sealed class RepositorioPedidos(NuevoContext nuevo) : IRepositorioPedidos
{
    // CA-01: un solo SaveChanges confirma el pedido, sus líneas y el número, o nada.
    public async Task GuardarAsync(Pedido pedido, CancellationToken ct = default)
    {
        nuevo.Pedidos.Add(pedido);
        await nuevo.SaveChangesAsync(ct);
    }

    // Las líneas son parte del pedido (owned): EF las trae con él.
    public async Task<IReadOnlyList<Pedido>> TodosAsync(CancellationToken ct = default) =>
        await nuevo.Pedidos.AsNoTracking().ToListAsync(ct);

    // Con seguimiento: entregar y facturar cambian su estado.
    public Task<Pedido?> BuscarAsync(string numero, CancellationToken ct = default) =>
        nuevo.Pedidos.FirstOrDefaultAsync(p => p.Numero == numero, ct);
}
