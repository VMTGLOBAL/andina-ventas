using Andina.Ventas.Web.Servicios;

namespace Andina.Ventas.Pruebas.Pantallas;

/// Documentos de ejemplo para las pruebas de detalle e impresión.
static class Documentos
{
    static readonly IReadOnlyList<LineaDocumento> Lineas =
    [
        new("ACE-001", "Aceite de motor", 3m, 10.00m, 30.00m),
        new("MON-24", "Monitor 24\"", 1m, 189.90m, 1218.39m),
    ];

    public static PedidoDetalle Pedido(string estado = "Pendiente", string numero = "PED-00004") =>
        new(numero, "3", "Ferretería & Pinturas", new(2026, 12, 12), estado, 1435.65m, Lineas, 1248.39m, 187.26m);

    public static FacturaDetalle Factura(string numero = "001-001-000000005") =>
        new(numero, "PED-00004", "Ferretería & Pinturas", new(2026, 12, 12), 1435.65m, 1248.39m, 187.26m, "Facturado", Lineas);
}
