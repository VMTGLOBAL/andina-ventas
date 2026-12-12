namespace Andina.Ventas.Api;

/// Errores con el cuerpo { "error": "mensaje" } (docs/contrato-api.md, «Reglas comunes»).
public static class ErroresHttp
{
    public static IResult Regla(string mensaje) =>
        Results.Json(new { error = mensaje }, statusCode: StatusCodes.Status422UnprocessableEntity);

    public static void UsarErroresDelContrato(this IApplicationBuilder app) => app.Use(async (contexto, siguiente) =>
    {
        try
        {
            await siguiente(contexto);
        }
        catch (BadHttpRequestException ex) when (!contexto.Response.HasStarted)
        {
            contexto.Response.StatusCode = ex.StatusCode;
            await contexto.Response.WriteAsJsonAsync(new { error = "La petición está mal formada" });
        }
    });
}
