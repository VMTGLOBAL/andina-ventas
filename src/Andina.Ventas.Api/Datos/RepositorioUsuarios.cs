using Andina.Ventas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Andina.Ventas.Api.Datos;

/// Usuarios y roles del legado, en solo lectura (CA-09): tampoco se anota la última visita.
public sealed class RepositorioUsuarios(LegadoContext legado) : IRepositorioUsuarios
{
    // La comparación del nombre la hace la base, con la misma intercalación que usa el legado.
    public async Task<Usuario?> BuscarAsync(string usuario, CancellationToken ct = default) =>
        await legado.Usuarios.FirstOrDefaultAsync(u => u.UserId == usuario, ct) is { } fila
            ? MapeoLegado.Usuario(fila)
            : null;

    public async Task<RolUsuario?> RolAsync(int id, CancellationToken ct = default) =>
        await legado.Roles.FirstOrDefaultAsync(r => r.Id == id, ct) is { } fila ? MapeoLegado.Rol(fila) : null;
}
