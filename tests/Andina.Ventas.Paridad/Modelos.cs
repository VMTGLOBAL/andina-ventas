using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Andina.Ventas.Paridad;

public sealed record Linea(string Producto, decimal Cantidad);

public sealed record Escenario(string Id, string Descripcion, string Cliente, List<Linea> Lineas,
    Dictionary<string, decimal?>? Aceptadas, string? Nota)
{
    public bool Completo => !string.IsNullOrWhiteSpace(Cliente) && Lineas.Count > 0
        && Lineas.All(l => !string.IsNullOrWhiteSpace(l.Producto))
        && (Aceptadas is null || Aceptadas.Values.All(v => v is not null));

    public override string ToString() => $"{Id} · {Descripcion}";
}

/// Resultado de negocio de una factura, igual para el legado y el sistema nuevo.
public sealed record Resultado(decimal Subtotal, decimal Iva, decimal Total, string? NumeroFactura,
    string? EstadoPedido, long Milisegundos)
{
    /// Para imprimir: número del pedido y nombre del cliente (en el legado, también el trans_no de la factura).
    public string? NumeroPedido { get; init; }
    public long TransNo { get; init; }
    public string? NombreCliente { get; init; }
}

/// Lo que muestra un documento impreso (pedido o factura), leído del PDF del legado o de la página de impresión del nuevo.
public sealed record Impreso(string Archivo, string? Falta)
{
    public bool Ok => Falta is null;
    public override string ToString() => Ok ? "completo" : "falta " + Falta;
}

public sealed record Selectores(SelectoresLogin Login, SelectoresFactura FacturaDirecta);
public sealed record SelectoresLogin(string Ruta, string Usuario, string Clave, string Empresa, string Entrar, string Listo);
public sealed record SelectoresFactura(string Ruta, string Cliente, string Producto, string Cantidad,
    string Agregar, string Facturar, string Confirmacion);

public static class Json
{
    public static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static T Leer<T>(string archivo) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, archivo)), Opciones)
        ?? throw new InvalidOperationException($"{archivo} está vacío.");
}

public sealed record ArchivoEscenarios(List<Escenario> Escenarios);

/// Revisa que un documento impreso lleve los datos que tiene que llevar.
/// Compara sin tildes, mayúsculas, espacios ni separadores: el PDF del legado y la página del nuevo los escriben distinto.
public static class Revision
{
    public static string Plano(string? s)
    {
        var d = WebUtility.HtmlDecode(s ?? "").Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d) if (c < 128 && char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    public static string Monto(decimal d) => d.ToString("#,##0.00", CultureInfo.InvariantCulture);

    /// Devuelve null si el texto contiene todos los valores; si no, los nombres de los que faltan.
    public static string? Faltantes(string texto, IEnumerable<(string Nombre, string? Valor)> datos)
    {
        var plano = Plano(texto);
        var faltan = datos.Where(d => string.IsNullOrEmpty(d.Valor) || !plano.Contains(Plano(d.Valor)))
            .Select(d => d.Nombre).ToList();
        return faltan.Count == 0 ? null : string.Join(", ", faltan);
    }
}
