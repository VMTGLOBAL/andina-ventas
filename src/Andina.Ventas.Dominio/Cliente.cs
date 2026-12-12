namespace Andina.Ventas.Dominio;

/// Descuento es una fracción: 0.05 es 5 %.
public sealed record Cliente(string Codigo, string Nombre, ListaPrecios Lista, decimal Descuento, bool Exento, bool Bloqueado)
{
    // CA-08
    public Resultado<Cliente> ParaDocumento() => Bloqueado
        ? Resultado<Cliente>.Falla("El cliente está bloqueado")
        : Resultado<Cliente>.Ok(this);
}
