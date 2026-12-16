using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Playwright;

namespace Andina.Ventas.Visuales;

/// Se crea una vez para todas las pruebas: compila y levanta el front, el API falso y el navegador.
public sealed class Entorno : IAsyncLifetime
{
    public ApiFalso Api { get; } = new();
    public string WebUrl { get; private set; } = "";
    public IBrowser Navegador { get; private set; } = null!;

    public static bool Visible { get; } = Environment.GetEnvironmentVariable("VISUALES_VISIBLE") == "1";
    public static string Raiz { get; } = BuscarRaiz();
    public static string Proyecto => Path.Combine(Raiz, "tests", "Andina.Ventas.Visuales");

    IPlaywright? _pw;
    Process? _web;
    readonly StringBuilder _logWeb = new();

    public async Task InitializeAsync()
    {
        try
        {
            await Api.IniciarAsync();
            await LevantarWebAsync();

            // Con msedge o chrome se usa el navegador ya instalado; con chromium, Playwright lo descarga una vez.
            // En Windows el predeterminado es Edge, que ya viene con el sistema.
            var canal = Environment.GetEnvironmentVariable("VISUALES_NAVEGADOR")
                ?? (OperatingSystem.IsWindows() ? "msedge" : "chromium");
            if (canal == "chromium" && Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
                throw new InvalidOperationException("No se pudo instalar Chromium para Playwright.");
            _pw = await Playwright.CreateAsync();
            Navegador = await _pw.Chromium.LaunchAsync(new()
            {
                Channel = canal == "chromium" ? null : canal,
                Headless = !Visible,
                SlowMo = Visible ? 400 : 0,
            });
        }
        catch
        {
            // xUnit no llama a DisposeAsync si esto falla: sin esto quedaría el front corriendo.
            await DisposeAsync();
            throw;
        }
    }

    async Task LevantarWebAsync()
    {
        // Carpeta de salida propia: no choca con la app que haya abierta con «dotnet run».
        var artefactos = Path.Combine(Proyecto, "bin", "front");
        var web = Path.Combine(Raiz, "src", "Andina.Ventas.Web");

        using (var build = Process.Start(Comando(Raiz, "build", web, "--artifacts-path", artefactos, "--nologo", "--disable-build-servers"))!)
        {
            var salida = build.StandardOutput.ReadToEndAsync();
            var errores = build.StandardError.ReadToEndAsync();
            await build.WaitForExitAsync();
            if (build.ExitCode != 0)
                throw new InvalidOperationException($"El front no compila:\n{await salida}\n{await errores}");
        }

        WebUrl = $"http://127.0.0.1:{PuertoLibre()}";
        var dll = Path.Combine(artefactos, "bin", "Andina.Ventas.Web", "debug", "Andina.Ventas.Web.dll");
        var inicio = Comando(web, dll, "--urls", WebUrl, $"--Api:Url={Api.Url}");
        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        _web = Process.Start(inicio)!;
        _web.OutputDataReceived += Anotar;
        _web.ErrorDataReceived += Anotar;
        _web.BeginOutputReadLine();
        _web.BeginErrorReadLine();

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var reloj = Stopwatch.StartNew();
        while (reloj.Elapsed < TimeSpan.FromSeconds(60))
        {
            if (_web.HasExited) break;
            try
            {
                if ((await http.GetAsync(WebUrl + "/entrar")).IsSuccessStatusCode) return;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { }
            await Task.Delay(300);
        }
        lock (_logWeb)
            throw new InvalidOperationException($"El front no respondió en {WebUrl}:\n{_logWeb}");
    }

    void Anotar(object _, DataReceivedEventArgs e)
    {
        if (e.Data is null) return;
        lock (_logWeb) _logWeb.AppendLine(e.Data);
    }

    static ProcessStartInfo Comando(string carpeta, params string[] argumentos)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = carpeta,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in argumentos) info.ArgumentList.Add(a);
        return info;
    }

    static int PuertoLibre()
    {
        using var escucha = new TcpListener(IPAddress.Loopback, 0);
        escucha.Start();
        return ((IPEndPoint)escucha.LocalEndpoint).Port;
    }

    static string BuscarRaiz()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Andina.Ventas.slnx"))) return dir.FullName;
        throw new InvalidOperationException("No encontré Andina.Ventas.slnx hacia arriba de " + AppContext.BaseDirectory);
    }

    public async Task DisposeAsync()
    {
        if (Navegador is not null) await Navegador.CloseAsync();
        _pw?.Dispose();
        _pw = null;
        if (_web is not null)
        {
            if (!_web.HasExited)
            {
                _web.Kill(entireProcessTree: true);
                await _web.WaitForExitAsync();
            }
            _web.Dispose();
            _web = null;
        }
        await Api.DisposeAsync();
    }
}

[CollectionDefinition("visuales", DisableParallelization = true)]
public sealed class ColeccionVisuales : ICollectionFixture<Entorno>;
