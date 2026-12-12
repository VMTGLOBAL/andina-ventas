using System.Security.Cryptography;
using System.Text;

namespace Andina.Ventas.Dominio;

/// Usuario del legado. ClaveMd5 es lo que guarda 0_users.password.
public sealed record Usuario(string Login, string Nombre, string ClaveMd5, int RolId, bool Inactivo)
{
    // CA-05: MD5 sin sal, como el legado (A-02); el hexadecimal no distingue mayúsculas.
    public bool ClaveEs(string clave) => string.Equals(
        Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(clave))), ClaveMd5, StringComparison.OrdinalIgnoreCase);
}

/// Rol del legado: secciones y áreas que tiene concedidas.
public sealed record RolUsuario(string Nombre, IReadOnlySet<int> Secciones, IReadOnlySet<int> Areas, bool Inactivo)
{
    // CA-07: un área cuenta solo si su sección también está en el rol (A-05).
    public bool Puede(int area) => Areas.Contains(area) && Secciones.Contains(area - area % 256);
}

/// Qué ve y qué puede hacer cada rol (specs/acceso.md, «Menú según el rol»).
public static class MenuPorRol
{
    const int Clientes = 3074;  // SA_CUSTOMER
    const int Pedidos = 3075;   // SA_SALESORDER
    const int Entregas = 3076;  // SA_SALESDELIVERY
    const int Facturas = 3077;  // SA_SALESINVOICE

    // CA-06: «inicio» no pide área; los productos se muestran con la de pedidos (A-06).
    public static IReadOnlyList<string> Menu(RolUsuario rol) =>
    [
        "inicio",
        .. new[] { ("clientes", Clientes), ("productos", Pedidos), ("pedidos", Pedidos), ("facturas", Facturas) }
            .Where(o => rol.Puede(o.Item2)).Select(o => o.Item1),
    ];

    public static IReadOnlyList<string> Acciones(RolUsuario rol) =>
    [
        .. new[] { ("entregar", Entregas), ("facturar", Facturas) }
            .Where(a => rol.Puede(a.Item2)).Select(a => a.Item1),
    ];
}

/// Lo que recibe quien entra. El API no lo guarda: la sesión la lleva el front.
public sealed record Sesion(string Usuario, string Nombre, string Rol, IReadOnlyList<string> Menu,
    IReadOnlyList<string> Acciones);

public sealed class ServicioAcceso(IRepositorioUsuarios usuarios)
{
    public async Task<Resultado<Sesion>> EntrarAsync(string usuario, string clave, CancellationToken ct = default)
    {
        // CA-02, CA-03, CA-04 y CA-08: el mismo mensaje, para no revelar qué usuarios existen (A-03).
        var rechazo = Resultado<Sesion>.Falla("Usuario o clave incorrectos");

        if (await usuarios.BuscarAsync(usuario, ct) is not { Inactivo: false } encontrado || !encontrado.ClaveEs(clave))
            return rechazo;
        if (await usuarios.RolAsync(encontrado.RolId, ct) is not { Inactivo: false } rol) return rechazo;

        // CA-01
        return Resultado<Sesion>.Ok(new Sesion(encontrado.Login, encontrado.Nombre, rol.Nombre,
            MenuPorRol.Menu(rol), MenuPorRol.Acciones(rol)));
    }
}
