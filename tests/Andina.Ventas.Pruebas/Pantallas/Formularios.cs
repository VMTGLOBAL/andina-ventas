using AngleSharp.Dom;

namespace Andina.Ventas.Pruebas.Pantallas;

/// CA-P12: la misma revisión para cualquier pantalla con formulario.
static class Formularios
{
    public static void Revisar(INodeList nodos)
    {
        var elementos = nodos.OfType<IElement>().SelectMany(e => e.QuerySelectorAll("*").Prepend(e)).ToList();
        var etiquetadas = elementos.Where(e => e.LocalName == "label")
            .Where(l => !string.IsNullOrWhiteSpace(l.TextContent))
            .Select(l => l.GetAttribute("for"))
            .ToHashSet();

        // Un campo oculto no es un control: nadie lo ve ni lo llena.
        var controles = elementos
            .Where(e => e.LocalName is "input" or "select" or "textarea" && e.GetAttribute("type") != "hidden")
            .ToList();
        Assert.All(controles, c => Assert.Contains(c.GetAttribute("id") ?? "(sin id)", etiquetadas));

        var botones = elementos.Where(e => e.LocalName == "button").ToList();
        Assert.All(botones, b => Assert.False(string.IsNullOrWhiteSpace(b.TextContent), b.OuterHtml));
    }
}
