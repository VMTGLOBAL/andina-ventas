using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Andina.Ventas.Paridad;

/// Todo se configura con variables de entorno; los valores por defecto son los de XAMPP en Windows.
public sealed class Configuracion
{
    public string LegadoUrl { get; } = Barra(Leer("LEGADO_URL", "http://localhost/fa-legado-ventas/app/"));
    public string NuevoUrl { get; } = Leer("NUEVO_URL", "http://localhost:5280").TrimEnd('/');
    public string WebUrl { get; } = Leer("WEB_URL", "http://localhost:5290").TrimEnd('/');
    public string Usuario { get; } = Leer("LEGADO_USUARIO", "alumno");
    public string Clave { get; } = Leer("LEGADO_CLAVE", "Alumno-Local-2026");
    // La X-Api-Key del sistema nuevo (CA-18 de specs/acceso.md). Sin la variable se usa una al azar, que el test
    // le pasa al API y al front que levanta; si los levantaste tú, define Api__Clave con la misma que usan.
    public string ClaveApi { get; } = Leer("Api__Clave",
        Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
    // La firma de clave_usuario (CA-28). Sin la variable se usa una al azar para el API que levanta el test.
    public string FirmaClaves { get; } = Leer("Claves__Firma",
        Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
    // Usuario del sistema nuevo, que solo puede leer fa_legado: el test lee los resultados del legado sin poder tocarlos.
    // Con Docker toma la misma cadena que el API (ConnectionStrings__Legado), que apunta al puerto 3307.
    public string Conexion { get; } = Leer("PARIDAD_CONEXION", Leer("ConnectionStrings__Legado",
        "Server=127.0.0.1;Port=3306;User=andina_app;Database=fa_legado"));
    public string Prefijo { get; } = Prefijo_(Leer("PARIDAD_PREFIJO", "0_"));
    public string Frente { get; } = Leer("PARIDAD_FRENTE", "facturas").ToLowerInvariant();
    public string Navegador { get; } = Leer("PARIDAD_NAVEGADOR",
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "msedge" : "chromium");
    public bool Visible { get; } = Leer("PARIDAD_VISIBLE", "0") == "1";
    public int LimiteMs { get; } = int.Parse(Leer("PARIDAD_LIMITE_MS", "2000"));
    public string CarpetaResultados { get; } = Leer("PARIDAD_RESULTADOS",
        Path.Combine(Raiz, "paridad-resultados"));

    /// Carpeta del repositorio (la que tiene Andina.Ventas.slnx): de ahí se arrancan el API y el front.
    public static string Raiz { get; } = RaizRepositorio();

    public bool ComparaFactura => Frente != "pedidos";

    /// En el frente pantallas el sistema nuevo se maneja por su front Blazor, como lo haría un vendedor.
    public bool PorPantalla => Frente == "pantallas";

    static string Leer(string nombre, string porDefecto) =>
        Environment.GetEnvironmentVariable(nombre) is { Length: > 0 } v ? v : porDefecto;

    static string Barra(string url) => url.EndsWith('/') ? url : url + "/";

    static string Prefijo_(string p) => Regex.IsMatch(p, "^[A-Za-z0-9_]*$")
        ? p : throw new InvalidOperationException($"PARIDAD_PREFIJO inválido: {p}");

    static string RaizRepositorio()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Andina.Ventas.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? Directory.GetCurrentDirectory();
    }
}
