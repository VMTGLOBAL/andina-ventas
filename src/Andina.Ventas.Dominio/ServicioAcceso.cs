namespace Andina.Ventas.Dominio;

/// Lo que se sabe de quien entra. El API no guarda sesión.
public sealed record Sesion(string Usuario, string Nombre, string Rol, IReadOnlyList<string> Menu,
    IReadOnlyList<string> Acciones);

public sealed class ServicioAcceso(IRepositorioUsuarios usuarios, IRepositorioClaves claves, IHasherClaves hasher)
{
    // CA-01. CA-09 y CA-25: del legado solo se lee (A-04); lo único que se escribe es el hash, en andina_nuevo.
    public async Task<Resultado<Sesion>> EntrarAsync(string usuario, string clave, CancellationToken ct = default)
    {
        // CA-02, CA-03, CA-04 y CA-08: siempre el mismo mensaje, para no revelar qué usuarios existen.
        static Resultado<Sesion> Rechazo() => Resultado<Sesion>.NoAutorizado("Usuario o clave incorrectos");

        if (await usuarios.BuscarAsync(usuario, ct) is not { Inactivo: false } encontrado) return Rechazo();
        var guardada = await claves.BuscarAsync(encontrado.Login, ct);
        // CA-27 y CA-28: el hash vale si lo firmamos nosotros y la clave no ha cambiado en el legado.
        var vigente = guardada is not null && encontrado.Reconoce(guardada, hasher);
        // CA-24 con hash vigente; CA-05 sin él. Nunca se prueba con los dos.
        var correcta = vigente ? hasher.Verifica(guardada!.Hash, clave) : encontrado.ClaveCorrecta(clave);
        if (!correcta) return Rechazo();
        if (await usuarios.RolAsync(encontrado.RolId, ct) is not { Inactivo: false } rol) return Rechazo();

        if (!vigente) await GuardarHashAsync(encontrado, clave, ct);
        return Resultado<Sesion>.Ok(new(encontrado.Login, encontrado.Nombre, rol.Nombre, rol.Menu(), rol.Acciones()));
    }

    // CA-23: si no se puede guardar, entra igual y se reintenta en su siguiente login.
    async Task GuardarHashAsync(Usuario usuario, string clave, CancellationToken ct)
    {
        try
        {
            await claves.GuardarAsync(usuario.Login, usuario.Guardar(hasher.Hashear(clave), hasher), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // El adaptador lo deja en el log.
        }
    }
}
