namespace Andina.Ventas.Dominio;

/// Factura de un pedido completo. Guarda lo que valía en el pedido (CA-35 de pedidos).
public sealed class Factura
{
    public required string Numero { get; init; }
    public required string Pedido { get; init; }
    public required string Entrega { get; init; }
    public required string Cliente { get; init; }
    public required string NombreCliente { get; init; }
    public required DateOnly Fecha { get; init; }
    public required bool IvaIncluido { get; init; }
    public required decimal SumaLineas { get; init; }
    public required decimal Subtotal { get; init; }
    public required decimal Iva { get; init; }
    public required decimal Total { get; init; }
    public required List<LineaDocumento> Lineas { get; init; }

    // CA-05 y CA-09: montos y líneas del pedido, sin recalcular.
    public static Factura De(Pedido pedido, string entrega, string numero, DateOnly fecha) => new()
    {
        Numero = numero,
        Pedido = pedido.Numero,
        Entrega = entrega,
        Cliente = pedido.Cliente,
        NombreCliente = pedido.NombreCliente,
        Fecha = fecha,
        IvaIncluido = pedido.IvaIncluido,
        SumaLineas = pedido.SumaLineas,
        Subtotal = pedido.Subtotal,
        Iva = pedido.Iva,
        Total = pedido.Total,
        Lineas = [.. pedido.Lineas.Select(l => l with { })], // cada documento tiene sus propias líneas
    };
}
