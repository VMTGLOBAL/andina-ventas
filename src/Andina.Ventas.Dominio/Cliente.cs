namespace Andina.Ventas.Dominio;

/// Sucursal activa de un cliente. Referencia es el branch_ref del legado; Exenta sale de su grupo de impuesto.
public sealed record Sucursal(string Codigo, string Referencia, bool Exenta);

/// Descuento es una fracción: 0.05 es 5 %. Sucursales trae solo las activas.
public sealed record Cliente(string Codigo, string Nombre, ListaPrecios Lista, decimal Descuento, bool Bloqueado,
    IReadOnlyList<Sucursal> Sucursales)
{
    // CA-22: la sucursal por defecto es la primera por branch_ref.
    public Sucursal? SucursalPorDefecto =>
        Sucursales.OrderBy(s => s.Referencia, StringComparer.InvariantCultureIgnoreCase).FirstOrDefault();

    // CA-22: la exención del cliente es la de su sucursal por defecto.
    public bool Exento => SucursalPorDefecto?.Exenta ?? false;

    // CA-23 y CA-24: la sucursal del documento es la indicada o, si no viene, la de por defecto.
    public Resultado<Sucursal> SucursalPara(string? codigo) =>
        (string.IsNullOrWhiteSpace(codigo) ? SucursalPorDefecto : Sucursales.FirstOrDefault(s => s.Codigo == codigo))
            is { } sucursal
            ? Resultado<Sucursal>.Ok(sucursal)
            : Resultado<Sucursal>.Falla("La sucursal no existe");

    // CA-08
    public Resultado<Cliente> ParaDocumento() => Bloqueado
        ? Resultado<Cliente>.Falla("El cliente está bloqueado")
        : Resultado<Cliente>.Ok(this);
}
