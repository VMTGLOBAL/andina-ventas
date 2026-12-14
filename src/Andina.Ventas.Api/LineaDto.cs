using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// La forma de las líneas en el cálculo y en el detalle del pedido y de la factura (docs/contrato-api.md).
public sealed record LineaDto(string Producto, string Descripcion, string Unidad, decimal Cantidad, decimal Precio,
    decimal Descuento, decimal Importe)
{
    public static LineaDto De(LineaDocumento l) =>
        new(l.Producto, l.Descripcion, l.Unidad, l.Cantidad, l.Precio, l.Descuento, l.Importe);
}
