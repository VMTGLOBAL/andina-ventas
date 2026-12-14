using System.Diagnostics.CodeAnalysis;

namespace Andina.Ventas.Web.Servicios;

/// Lo que devuelve el API: el valor, o el código HTTP y el mensaje de { "error": "..." }. Código 0: no hubo respuesta.
public sealed record RespuestaApi<T>(T? Valor, string? Error, int Codigo)
{
    [MemberNotNullWhen(true, nameof(Valor))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool Exito => Error is null;

    public static RespuestaApi<T> Ok(T valor, int codigo = 200) => new(valor, null, codigo);

    public static RespuestaApi<T> Falla(int codigo, string error) => new(default, error, codigo);
}
