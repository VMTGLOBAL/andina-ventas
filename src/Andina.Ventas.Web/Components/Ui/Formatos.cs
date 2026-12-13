using System.Globalization;

namespace Andina.Ventas.Web.Components.Ui;

/// Formatos de pantalla: español de Ecuador.
public static class Formatos
{
    static readonly CultureInfo Ecuador = CultureInfo.GetCultureInfo("es-EC");

    // CA-P11
    public static string Dinero(decimal valor) => "$ " + Redondear(valor).ToString("N2", Ecuador);

    // CA-P11: valor invariante para data-valor.
    public static string Invariante(decimal valor) => Redondear(valor).ToString("0.00", CultureInfo.InvariantCulture);

    public static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    /// De fracción a porcentaje: 0.15 → «15 %».
    public static string Porcentaje(decimal fraccion) => (fraccion * 100).ToString("0.##", Ecuador) + " %";

    /// Sin ceros de relleno: 3.0000 → «3». También es el data-cantidad del documento.
    public static string Cantidad(decimal valor) => valor.ToString("0.####", CultureInfo.InvariantCulture);

    static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
