namespace Andina.Ventas.Dominio;

/// El grupo de impuesto del legado está en la sucursal: cada una dice si es exenta.
public sealed record SucursalCliente(string Codigo, bool Exenta);

/// Descuento es una fracción: 0.05 es 5 %. Exento es el de la sucursal por defecto, la primera.
public sealed record Cliente(string Codigo, string Nombre, ListaPrecios Lista, decimal Descuento, bool Exento, bool Bloqueado,
    IReadOnlyList<SucursalCliente>? Sucursales = null)
{
    /// La que se usa si el documento no indica otra.
    public string? Sucursal => Sucursales is [var primera, ..] ? primera.Codigo : null;

    // CA-08
    public Resultado<Cliente> ParaDocumento() => Bloqueado
        ? Resultado<Cliente>.Falla("El cliente está bloqueado")
        : Resultado<Cliente>.Ok(this);
}
