using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Andina.Ventas.Api.Datos;

/// Hace una consulta real en cada base: comprueba conexión, permisos y tablas.
public sealed class ComprobadorBases(IServiceScopeFactory ambitos, ILogger<ComprobadorBases> registro) : IComprobadorBases
{
    public async Task<EstadoBases> ComprobarAsync(CancellationToken ct = default) => new(
        await RespondeAsync<LegadoContext>(c => c.Clientes.AnyAsync(ct)),
        await RespondeAsync<NuevoContext>(c => c.Numeraciones.AnyAsync(ct)));

    async Task<bool> RespondeAsync<TContexto>(Func<TContexto, Task> consulta) where TContexto : DbContext
    {
        try
        {
            // El contexto se crea dentro del try: detectar la versión del servidor ya abre la conexión.
            using var ambito = ambitos.CreateScope();
            await consulta(ambito.ServiceProvider.GetRequiredService<TContexto>());
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            registro.LogWarning(ex, "La base de {Contexto} no responde", typeof(TContexto).Name);
            return false;
        }
    }
}
