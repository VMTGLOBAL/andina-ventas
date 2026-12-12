namespace Andina.Ventas.Dominio;

public static class Dinero
{
    // El 0.00m fija dos decimales, para que 10 salga como 10.00 en JSON.
    public static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero) + 0.00m;
}
