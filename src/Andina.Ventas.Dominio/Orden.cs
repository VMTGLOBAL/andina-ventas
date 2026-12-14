namespace Andina.Ventas.Dominio;

/// El orden de las listas de documentos.
public static class Orden
{
    // Por fecha y, dentro del día, por número: a más largo o mayor, más nuevo.
    public static IReadOnlyList<T> DelMasNuevoAlMasViejo<T>(IEnumerable<T> documentos, Func<T, DateOnly> fecha,
        Func<T, string> numero) =>
    [
        .. documentos.OrderByDescending(fecha)
            .ThenByDescending(d => numero(d).Length)
            .ThenByDescending(numero, StringComparer.Ordinal),
    ];
}
