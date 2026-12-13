using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api.Datos;

/// Las entregas del sistema nuevo, en andina_nuevo.
public sealed class RepositorioEntregas(NuevoContext nuevo) : IRepositorioEntregas
{
    // CA-01 y CA-06: un solo SaveChanges sobre andina_nuevo: entrega, número y estado del pedido.
    public async Task GuardarAsync(Entrega entrega, CancellationToken ct = default)
    {
        nuevo.Entregas.Add(entrega);
        await nuevo.SaveChangesAsync(ct);
    }
}
