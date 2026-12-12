namespace Andina.Ventas.Dominio;

/// Descuento es una fracción: 0.05 es 5 %. Sucursal es la que se usa si el documento no indica otra.
public sealed record Cliente(string Codigo, string Nombre, ListaPrecios Lista, decimal Descuento, bool Exento, bool Bloqueado,
    string? Sucursal = null)
{
    // CA-08
    public Resultado<Cliente> ParaDocumento() => Bloqueado
        ? Resultado<Cliente>.Falla("El cliente está bloqueado")
        : Resultado<Cliente>.Ok(this);
}
