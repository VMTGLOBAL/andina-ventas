using System.Diagnostics;

namespace Andina.Ventas.Paridad;

/// Arranca una aplicación de src/ con dotnet run mientras dura el test, y la detiene al final.
/// Si ya hay algo respondiendo en su dirección (porque la levantaste tú), la usa y no la toca.
public sealed class Servicio : IDisposable
{
    readonly Process? _proceso;
    readonly string _registro;

    public string Nombre { get; }

    Servicio(string nombre, Process? proceso, string registro) => (Nombre, _proceso, _registro) = (nombre, proceso, registro);

    public static async Task<Servicio> AsegurarAsync(string proyecto, string url, string salud,
        Dictionary<string, string> entorno, string carpetaResultados)
    {
        var registro = Path.Combine(carpetaResultados, $"{proyecto}.log");
        if (await RespondeAsync(salud)) return new Servicio(proyecto, null, registro);

        var carpeta = Path.Combine(Configuracion.Raiz, "src", proyecto);
        if (!Directory.Exists(carpeta))
            throw new InvalidOperationException($"No existe src/{proyecto}. Migra la base común primero.");

        Directory.CreateDirectory(carpetaResultados);
        var inicio = new ProcessStartInfo("dotnet", ["run", "--project", carpeta, "--urls", url])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        foreach (var (clave, valor) in entorno) inicio.Environment[clave] = valor;

        var proceso = Process.Start(inicio)!;
        var salida = File.CreateText(registro);
        salida.AutoFlush = true;
        proceso.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (salida) salida.WriteLine(e.Data); };
        proceso.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (salida) salida.WriteLine(e.Data); };
        proceso.BeginOutputReadLine();
        proceso.BeginErrorReadLine();

        var servicio = new Servicio(proyecto, proceso, registro);
        // La primera vez compila: hasta dos minutos.
        for (var i = 0; i < 120; i++)
        {
            if (proceso.HasExited) break;
            if (await RespondeAsync(salud)) return servicio;
            await Task.Delay(1000);
        }
        servicio.Dispose();
        throw new InvalidOperationException(
            $"{proyecto} no respondió en {url}. Mira paridad-resultados/{proyecto}.log.");
    }

    static async Task<bool> RespondeAsync(string url)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        try { return (await http.GetAsync(url)).IsSuccessStatusCode; }
        catch { return false; }
    }

    /// Detiene dotnet run y la aplicación que lanzó.
    public void Dispose()
    {
        if (_proceso is null) return;
        try { if (!_proceso.HasExited) _proceso.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { }
        _proceso.Dispose();
    }
}
