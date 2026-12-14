namespace Andina.Ventas.Dominio;

/// Nota de entrega de un pedido completo. Los montos están en los términos de la lista del pedido.
public sealed class Entrega
{
    public required string Numero { get; init; }
    public required string Pedido { get; init; }
    public required DateOnly Fecha { get; init; }
    public required bool IvaIncluido { get; init; }
    public required decimal SumaLineas { get; init; }
    public required decimal Subtotal { get; init; }
    public required decimal Iva { get; init; }
    public required decimal Total { get; init; }
    public required List<LineaDocumento> Lineas { get; init; }

    // CA-01 y CA-03: todas las líneas y los montos del pedido, sin recalcular.
    public static Entrega De(Pedido pedido, string numero, DateOnly fecha) => new()
    {
        Numero = numero,
        Pedido = pedido.Numero,
        Fecha = fecha,
        IvaIncluido = pedido.IvaIncluido,
        SumaLineas = pedido.SumaLineas,
        Subtotal = pedido.Subtotal,
        Iva = pedido.Iva,
        Total = pedido.Total,
        Lineas = [.. pedido.Lineas.Select(l => l with { })], // cada documento tiene sus propias líneas
    };
}
