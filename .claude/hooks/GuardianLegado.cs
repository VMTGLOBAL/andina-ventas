#:property PublishAot=false
// Hook PreToolUse: el legado es de solo lectura.
// El legado vive en otro repositorio (fa-legado-ventas) que se abre con --add-dir.
// Bloquea Edit, Write y NotebookEdit sobre cualquier archivo dentro de una carpeta
// fa-legado-ventas, y los comandos de Bash o PowerShell que escriben, mueven o borran ahí.
// Si defines la variable LEGADO_DIR, también protege esa ruta aunque la carpeta se llame distinto.
// Sale con código 2 y explica por qué: ese texto le llega a Claude.
using System.Text.Json;
using System.Text.RegularExpressions;

var entrada = Console.In.ReadToEnd();
using var doc = JsonDocument.Parse(entrada);
var raiz = doc.RootElement;
var herramienta = raiz.TryGetProperty("tool_name", out var t) ? t.GetString() ?? "" : "";
var datos = raiz.TryGetProperty("tool_input", out var d) ? d : default;
string Campo(string n) => datos.ValueKind == JsonValueKind.Object && datos.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

var actual = (raiz.TryGetProperty("cwd", out var c) ? c.GetString() : null)
             ?? Environment.GetEnvironmentVariable("CLAUDE_PROJECT_DIR")
             ?? Directory.GetCurrentDirectory();

static string Normalizar(string ruta) => ruta.Replace('\\', '/').TrimEnd('/').ToLowerInvariant();
var legadoExtra = Environment.GetEnvironmentVariable("LEGADO_DIR");
var extra = string.IsNullOrWhiteSpace(legadoExtra) ? null : Normalizar(Path.GetFullPath(legadoExtra));

bool EsDelLegado(string ruta)
{
    if (string.IsNullOrWhiteSpace(ruta)) return false;
    ruta = ruta.Trim().Trim('"', '\'');
    string completa;
    try { completa = Normalizar(Path.GetFullPath(Path.IsPathRooted(ruta) ? ruta : Path.Combine(actual, ruta))); }
    catch { completa = Normalizar(ruta); }
    if (Regex.IsMatch(completa, @"(^|/)fa-legado-ventas(/|$)")) return true;
    return extra != null && (completa == extra || completa.StartsWith(extra + "/"));
}

string? motivo = null;
switch (herramienta)
{
    case "Edit":
    case "Write":
    case "MultiEdit":
        if (EsDelLegado(Campo("file_path"))) motivo = $"{herramienta} sobre {Campo("file_path")}";
        break;
    case "NotebookEdit":
        if (EsDelLegado(Campo("notebook_path"))) motivo = $"NotebookEdit sobre {Campo("notebook_path")}";
        break;
    case "Bash":
    case "PowerShell":
        var cmd = Campo("command");
        foreach (var parte in Regex.Split(cmd, @"&&|\|\||;|\|"))
        {
            var p = parte.Trim();
            var redir = Regex.Match(p, @">>?\s*(""[^""]+""|'[^']+'|[^\s]+)");
            if (redir.Success && EsDelLegado(redir.Groups[1].Value)) { motivo = $"redirección a {redir.Groups[1].Value}"; break; }
            var m = Regex.Match(p, @"^(sudo\s+)?(rm|rmdir|del|erase|Remove-Item|ri|mv|move|Move-Item|Rename-Item|sed|perl|Set-Content|Add-Content|Out-File|Clear-Content|New-Item|ni|tee|truncate|touch|cp|copy|Copy-Item|cpi)\b(.*)$", RegexOptions.IgnoreCase);
            if (!m.Success) continue;
            var orden = m.Groups[2].Value.ToLowerInvariant();
            var argumentos = Regex.Matches(m.Groups[3].Value, "\"[^\"]*\"|'[^']*'|\\S+").Select(x => x.Value).Where(a => !a.StartsWith("-")).ToList();
            if (orden is "sed" or "perl" && !Regex.IsMatch(m.Groups[3].Value, @"(^|\s)-\w*i")) continue; // sin -i solo lee
            // cp/Copy-Item solo escriben en el destino (el último argumento)
            var revisar = orden is "cp" or "copy" or "copy-item" or "cpi" ? argumentos.TakeLast(1) : argumentos;
            var tocada = revisar.FirstOrDefault(EsDelLegado);
            if (tocada != null) { motivo = $"{m.Groups[2].Value} sobre {tocada}"; break; }
        }
        break;
}

if (motivo is null) return 0;

Console.Error.WriteLine(
    $"Bloqueado por GuardianLegado: {motivo}. " +
    "El legado (fa-legado-ventas) es la referencia de comportamiento y es de solo lectura. " +
    "Escribe el código nuevo en este repositorio y, si el legado tiene un error, anótalo en la sección Decisiones de la spec.");
return 2;