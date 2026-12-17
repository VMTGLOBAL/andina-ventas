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

    // CA-27 y CA-28: la huella deja de coincidir si cambia la clave en el legado o si alguien toca el hash.
    public ClaveGuardada Guardar(string hash, IHasherClaves hasher) =>
        new(hash, hasher.Hashear(hasher.Firmar(LoFirmado(hash))));

    public bool Reconoce(ClaveGuardada guardada, IHasherClaves hasher) =>
        hasher.Verifica(guardada.HuellaLegado, hasher.Firmar(LoFirmado(guardada.Hash)));

    // Con el largo del login delante, para que dos combinaciones distintas no den el mismo texto.
    string LoFirmado(string hash) => $"{Login.Length}:{Login}\n{claveMd5.ToLowerInvariant()}\n{hash}";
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
