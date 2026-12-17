namespace Andina.Ventas.Pruebas;

/// La clave con la que las pruebas levantan el API (CA-18 de specs/acceso.md).
public static class ApiDePrueba
{
    public const string Clave = "clave-de-prueba-7f3a91";

    /// La firma de clave_usuario en las pruebas (CA-28).
    public const string Firma = "firma-de-prueba-no-secreta-4c81e2a96b";

    public static HttpClient ConClave(this HttpClient cliente)
    {
        cliente.DefaultRequestHeaders.Add("X-Api-Key", Clave);
        return cliente;
    }
}
