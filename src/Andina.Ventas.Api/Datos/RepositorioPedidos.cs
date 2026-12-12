using Andina.Ventas.Dominio;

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
}
