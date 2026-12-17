using System.Security.Cryptography;
using System.Text;

namespace Andina.Ventas.Api;

/// La clave compartida con la que se llama al API (specs/acceso.md). Identifica a la aplicación, no a la persona.
public static class ClaveApi
{
    const string Encabezado = "X-Api-Key";

    public static IApplicationBuilder ExigirClaveApi(this WebApplication app)
    {
        var esperada = HuellaConfigurada(app.Configuration);

        return app.Use(async (contexto, siguiente) =>
        {
            var peticion = contexto.Request;
            var recibida = peticion.Headers[Encabezado].ToString();
            // CA-21: nada de lo que viene después la ve, tampoco la página de error de Development.
            peticion.Headers.Remove(Encabezado);

            // CA-18
            if (!EsLibre(peticion) && !Coincide(recibida, esperada))
            {
                await Errores.NoAutorizado("No autorizado").ExecuteAsync(contexto);
                return;
            }

            await siguiente(contexto);
        });
    }

    // CA-20
    static byte[] HuellaConfigurada(IConfiguration configuracion) =>
        configuracion["Api:Clave"] is { } valor && !string.IsNullOrWhiteSpace(valor)
            ? Huella(valor)
            : throw new InvalidOperationException(
                "Falta la configuración Api:Clave (variable de entorno Api__Clave). El API no arranca sin ella.");

    // CA-18: todo pide clave salvo esto; una ruta nueva queda protegida sin hacer nada.
    static bool EsLibre(HttpRequest peticion) =>
        HttpMethods.IsGet(peticion.Method) && peticion.Path.Equals("/api/salud", StringComparison.OrdinalIgnoreCase);

    // CA-19: se comparan los SHA-256, del mismo largo, para que el tiempo tampoco delate el largo de la clave.
    static bool Coincide(string recibida, byte[] esperada) =>
        CryptographicOperations.FixedTimeEquals(Huella(recibida), esperada);

    static byte[] Huella(string valor) => SHA256.HashData(Encoding.UTF8.GetBytes(valor));
}
