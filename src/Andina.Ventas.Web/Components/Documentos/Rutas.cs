namespace Andina.Ventas.Web.Components.Documentos;

/// Direcciones de las pantallas de un documento. El número no se interpreta: solo se escapa.
public static class Rutas
{
    public static string Pedido(string numero) => $"/pedidos/{Uri.EscapeDataString(numero)}";

    public static string Factura(string numero) => $"/facturas/{Uri.EscapeDataString(numero)}";

    public static string Imprimir(string rutaDelDocumento) => rutaDelDocumento + "/imprimir";
}
