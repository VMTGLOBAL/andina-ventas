using System.Diagnostics.CodeAnalysis;

namespace Andina.Ventas.Dominio;

/// Resultado explícito de una operación de negocio: no se usan excepciones para los rechazos.
public sealed class Resultado<T>
{
    Resultado(bool exito, T? valor, string? error) => (Exito, Valor, Error) = (exito, valor, error);

    [MemberNotNullWhen(true, nameof(Valor))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool Exito { get; }

    public T? Valor { get; }
    public string? Error { get; }

    public static Resultado<T> Ok(T valor) => new(true, valor, null);
    public static Resultado<T> Falla(string error) => new(false, default, error);
}
