using System.Globalization;
using System.Text.RegularExpressions;

namespace Andina.Ventas.Dominio;

/// Los valores son las constantes de tipo del legado.
public enum TipoDocumento
{
    Factura = 10,
    NotaEntrega = 13,
    Pedido = 30,
    Cotizacion = 32,
}

/// Formato de un número, escrito como en el legado: 001-001-{000000001}.
public sealed partial record FormatoNumero(string Antes, int Ancho, string Despues)
{
    [GeneratedRegex(@"^(?<antes>.*?)\{(?<digitos>\d+)\}(?<despues>.*)$")]
    private static partial Regex Patron();

    public static string PorDefecto(TipoDocumento tipo) => tipo switch
    {
        TipoDocumento.Factura => "001-001-{000000001}",
        TipoDocumento.NotaEntrega => "NE-{000001}", // CA-25
        TipoDocumento.Pedido => "PED-{00001}",
        TipoDocumento.Cotizacion => "COT-{00001}",
        _ => "{00001}",
    };

    public static FormatoNumero? Leer(string? patron) =>
        patron is not null && Patron().Match(patron) is { Success: true } m
            ? new FormatoNumero(m.Groups["antes"].Value, m.Groups["digitos"].Length, m.Groups["despues"].Value)
            : null;

    /// La parte numérica de una referencia; 0 si la referencia no tiene este formato.
    public int Numero(string referencia)
    {
        if (referencia.Length <= Antes.Length + Despues.Length
            || !referencia.StartsWith(Antes, StringComparison.Ordinal)
            || !referencia.EndsWith(Despues, StringComparison.Ordinal)) return 0;

        var digitos = referencia.AsSpan(Antes.Length, referencia.Length - Antes.Length - Despues.Length);
        return int.TryParse(digitos, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;
    }

    public string Aplicar(int numero) =>
        Antes + numero.ToString(CultureInfo.InvariantCulture).PadLeft(Ancho, '0') + Despues;
}

public sealed class ServicioNumeracion(IReferenciasLegado legado, IContadorDocumentos contador)
{
    // CA-07: el mayor entre el último del legado y el último del sistema nuevo, más uno.
    // El número queda anotado y se confirma al guardar el documento (misma unidad de trabajo).
    public async Task<string> SiguienteAsync(TipoDocumento tipo, CancellationToken ct = default)
    {
        var formato = FormatoNumero.Leer(await legado.PatronAsync(tipo, ct))
            ?? FormatoNumero.Leer(FormatoNumero.PorDefecto(tipo))!;

        var referencias = await legado.ReferenciasAsync(tipo, ct);
        var delLegado = referencias.Select(formato.Numero).DefaultIfEmpty(0).Max();
        var siguiente = Math.Max(delLegado, await contador.UltimoAsync(tipo, ct)) + 1;

        await contador.AnotarAsync(tipo, siguiente, ct);
        return formato.Aplicar(siguiente);
    }
}
