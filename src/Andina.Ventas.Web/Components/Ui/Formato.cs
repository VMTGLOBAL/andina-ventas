using System.Globalization;

namespace Andina.Ventas.Web.Components.Ui;

/// Formato de Ecuador para montos, fechas y porcentajes.
public static class Formato
{
    static readonly CultureInfo Ecuador = CultureInfo.GetCultureInfo("es-EC");

    public static string Monto(decimal valor) => "$ " + valor.ToString("N2", Ecuador);

    /// El valor para «data-valor»: punto decimal y sin miles.
    public static string Invariante(decimal valor) => valor.ToString("F2", CultureInfo.InvariantCulture);

    public static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// Recibe la fracción del contrato: 0.15 se ve como «15 %».
    public static string Porcentaje(decimal fraccion) => (fraccion * 100).ToString("0.##", Ecuador) + " %";

    /// El descuento de una línea, como en el PDF del legado: «5,00 %», o nada si no hay.
    public static string Descuento(decimal fraccion) =>
        fraccion == 0 ? "" : (fraccion * 100).ToString("N2", Ecuador) + " %";

    /// Sin ceros de más: 2.00 es «2» y 2.5 es «2,5».
    public static string Cantidad(decimal valor) => valor.ToString("0.####", Ecuador);

    /// La cantidad para «data-cantidad»: igual, con punto decimal.
    public static string CantidadInvariante(decimal valor) => valor.ToString("0.####", CultureInfo.InvariantCulture);
}
