using System.Text;
using System.Text.Json;
using Microsoft.Playwright;

namespace Andina.Ventas.Paridad;

/// Se crea una vez para todos los escenarios: levanta el API (y el front en pantallas), abre el navegador,
/// entra al legado y escribe el informe al final.
public sealed class Entorno : IAsyncLifetime
{
    public Configuracion Cfg { get; } = new();
    public LegadoUi Legado { get; private set; } = null!;
    public ApiNuevo Nuevo { get; private set; } = null!;
    public NuevoWeb? Web { get; private set; }
    public List<Comparacion> Informe { get; } = [];
    public string? ErrorInicio { get; private set; }

    readonly List<Servicio> _servicios = [];
    IPlaywright? _pw;
    IBrowser? _navegador;
    readonly HttpClient _http;

    public Entorno()
    {
        _http = new HttpClient { BaseAddress = new Uri(Cfg.NuevoUrl), Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.Add("X-Api-Key", Cfg.ClaveApi);
    }

    public async Task InitializeAsync()
    {
        Nuevo = new ApiNuevo(_http, Cfg);
        try
        {
            // Mismas cadenas de conexión que usaría el API levantado a mano (appsettings.json o variables de entorno).
            _servicios.Add(await Servicio.AsegurarAsync("Andina.Ventas.Api", Cfg.NuevoUrl, Cfg.NuevoUrl + "/api/salud",
                new() { ["Api__Clave"] = Cfg.ClaveApi, ["Claves__Firma"] = Cfg.FirmaClaves }, Cfg.CarpetaResultados));
            if (Cfg.PorPantalla)
                _servicios.Add(await Servicio.AsegurarAsync("Andina.Ventas.Web", Cfg.WebUrl, Cfg.WebUrl,
                    new() { ["Api__Url"] = Cfg.NuevoUrl, ["Api__Clave"] = Cfg.ClaveApi }, Cfg.CarpetaResultados));
        }
        catch (InvalidOperationException ex) { ErrorInicio = ex.Message; return; }
        ErrorInicio = await Nuevo.SaludAsync();
        if (ErrorInicio is not null) return;

        // Con msedge o chrome se usa el navegador ya instalado; con chromium, Playwright lo descarga una vez.
        if (Cfg.Navegador == "chromium" && Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
        {
            ErrorInicio = "No pude instalar Chromium para Playwright. Usa PARIDAD_NAVEGADOR=msedge o chrome.";
            return;
        }
        _pw = await Playwright.CreateAsync();
        _navegador = await _pw.Chromium.LaunchAsync(new()
        {
            Channel = Cfg.Navegador == "chromium" ? null : Cfg.Navegador,
            Headless = !Cfg.Visible,
            SlowMo = Cfg.Visible ? 250 : 0,
        });
        var pagina = await _navegador.NewPageAsync();
        Legado = new LegadoUi(pagina, Cfg, Json.Leer<Selectores>("selectores-legado.json"));
        try { await Legado.EntrarAsync(); }
        catch (Exception ex) { ErrorInicio = $"No pude entrar al legado en {Cfg.LegadoUrl}: {ex.Message}"; return; }

        if (!Cfg.PorPantalla) return;
        // Cada sistema en su propia ventana del navegador, sin compartir cookies.
        var contexto = await _navegador.NewContextAsync(new() { ViewportSize = new() { Width = 1366, Height = 900 } });
        Web = new NuevoWeb(await contexto.NewPageAsync(), Cfg);
        try { await Web.FotografiarPantallasAsync(); }
        catch (Exception ex) { ErrorInicio = $"El front no responde en {Cfg.WebUrl} o le falta un data-prueba: {ex.Message}"; }
    }

    public async Task DisposeAsync()
    {
        if (Informe.Count > 0) EscribirInforme();
        if (_navegador is not null) await _navegador.CloseAsync();
        _pw?.Dispose();
        _http.Dispose();
        foreach (var s in _servicios) s.Dispose();
    }

    void EscribirInforme()
    {
        Directory.CreateDirectory(Cfg.CarpetaResultados);
        var nombre = Path.Combine(Cfg.CarpetaResultados, $"{Cfg.Frente}-{DateTime.Now:yyyyMMdd-HHmmss}");
        File.WriteAllText(nombre + ".json", JsonSerializer.Serialize(Informe, Json.Opciones));

        var md = new StringBuilder();
        md.AppendLine($"# Paridad · frente {Cfg.Frente} · {DateTime.Now:yyyy-MM-dd HH:mm}");
        md.AppendLine();
        md.AppendLine("| Escenario | Campo | Legado | Nuevo | Esperado | Resultado |");
        md.AppendLine("|---|---|---|---|---|---|");
        foreach (var c in Informe)
            foreach (var f in c.Campos)
                md.AppendLine($"| {c.Escenario} | {f.Nombre} | {f.Legado} | {f.Nuevo} | {f.Esperado} | {f.Veredicto} |");
        File.WriteAllText(nombre + ".md", md.ToString());
    }
}

[CollectionDefinition("paridad", DisableParallelization = true)]
public sealed class ColeccionParidad : ICollectionFixture<Entorno>;
