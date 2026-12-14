namespace Andina.Ventas.Dominio;

/// Lo que se sabe de quien entra. El API no guarda sesión.
public sealed record Sesion(string Usuario, string Nombre, string Rol, IReadOnlyList<string> Menu,
    IReadOnlyList<string> Acciones);

public sealed class ServicioAcceso(IRepositorioUsuarios usuarios)
{
    // CA-01. CA-09: solo lee; no se anota la última visita (A-04).
    public async Task<Resultado<Sesion>> EntrarAsync(string usuario, string clave, CancellationToken ct = default)
    {
        // CA-02, CA-03, CA-04 y CA-08: siempre el mismo mensaje, para no revelar qué usuarios existen.
        static Resultado<Sesion> Rechazo() => Resultado<Sesion>.NoAutorizado("Usuario o clave incorrectos");

        if (await usuarios.BuscarAsync(usuario, ct) is not { Inactivo: false } encontrado
            || !encontrado.ClaveCorrecta(clave)) return Rechazo();
        if (await usuarios.RolAsync(encontrado.RolId, ct) is not { Inactivo: false } rol) return Rechazo();

        return Resultado<Sesion>.Ok(new(encontrado.Login, encontrado.Nombre, rol.Nombre, rol.Menu(), rol.Acciones()));
    }
}
