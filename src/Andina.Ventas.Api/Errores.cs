using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// El único sitio donde un error se traduce a HTTP: siempre { "error": "mensaje" } (docs/contrato-api.md).
public static class Errores
{
    static IResult Responder(int codigo, string mensaje) => Results.Json(new { error = mensaje }, statusCode: codigo);

    public static IResult PeticionMala(string mensaje) => Responder(StatusCodes.Status400BadRequest, mensaje);

    public static IResult NoExiste(string mensaje) => Responder(StatusCodes.Status404NotFound, mensaje);

    public static IResult NoAutorizado(string mensaje) => Responder(StatusCodes.Status401Unauthorized, mensaje);

    // CA-26
    public static IResult AHttp<T>(this Resultado<T> resultado, Func<T, IResult> exito)
    {
        if (resultado.Exito) return exito(resultado.Valor);

        var codigo = resultado.Tipo switch
        {
            TipoError.PeticionMala => StatusCodes.Status400BadRequest,
            TipoError.NoExiste => StatusCodes.Status404NotFound,
            TipoError.Conflicto => StatusCodes.Status409Conflict,
            TipoError.NoAutorizado => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status422UnprocessableEntity,
        };
        return Responder(codigo, resultado.Error);
    }

    /// Hace que un parámetro o un JSON que no se puede leer llegue como excepción, para darle el mismo cuerpo.
    public static IServiceCollection AgregarErrores(this IServiceCollection servicios) =>
        servicios.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);

    // CA-26
    public static IApplicationBuilder UsarErrores(this IApplicationBuilder app) => app.Use(async (contexto, siguiente) =>
    {
        var malFormada = false;
        try
        {
            await siguiente(contexto);
            // Un cuerpo que no es JSON lo rechaza el enrutamiento con un 415 vacío, sin excepción.
            malFormada = contexto.Response.StatusCode == StatusCodes.Status415UnsupportedMediaType;
        }
        catch (BadHttpRequestException) when (!contexto.Response.HasStarted)
        {
            malFormada = true;
        }

        if (malFormada && !contexto.Response.HasStarted)
            await PeticionMala("La petición está mal formada").ExecuteAsync(contexto);
    });
}
