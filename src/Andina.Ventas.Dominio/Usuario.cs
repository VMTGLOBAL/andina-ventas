using System.Security.Cryptography;
using System.Text;

namespace Andina.Ventas.Dominio;

/// Un usuario del legado. No es un record para que la clave guardada no salga en un ToString.
public sealed class Usuario(string login, string nombre, string claveMd5, int rolId, bool inactivo)
{
    public string Login { get; } = login;
    public string Nombre { get; } = nombre;
    public int RolId { get; } = rolId;
    public bool Inactivo { get; } = inactivo;

    // CA-05: el legado guarda el MD5 sin sal en hexadecimal (A-02).
    public bool ClaveCorrecta(string clave) => string.Equals(
        Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(clave))), claveMd5, StringComparison.OrdinalIgnoreCase);
}

/// Un rol del legado: cada área pide además su sección.
public sealed record Rol(int Id, string Nombre, bool Inactivo, IReadOnlySet<int> Secciones, IReadOnlySet<int> Areas)
{
    const int Clientes = 3074, Pedidos = 3075, Entregas = 3076, Facturas = 3077;

    // CA-07: la sección de un área es el área sin su último byte.
    public bool Permite(int area) => Areas.Contains(area) && Secciones.Contains(area - area % 256);

    // CA-06: productos se ve con el permiso de pedidos (A-06).
    public IReadOnlyList<string> Menu() =>
    [
        "inicio",
        .. Permitidas(("clientes", Clientes), ("productos", Pedidos), ("pedidos", Pedidos), ("facturas", Facturas)),
    ];

    public IReadOnlyList<string> Acciones() => [.. Permitidas(("entregar", Entregas), ("facturar", Facturas))];

    IEnumerable<string> Permitidas(params (string Nombre, int Area)[] opciones) =>
        opciones.Where(o => Permite(o.Area)).Select(o => o.Nombre);
}
