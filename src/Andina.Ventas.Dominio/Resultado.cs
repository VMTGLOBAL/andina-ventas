using System.Diagnostics.CodeAnalysis;

namespace Andina.Ventas.Dominio;

/// Por qué falló una operación.
public enum TipoError
{
    /// Un dato de la petición está fuera de lo admitido.
    PeticionMala,
    /// El documento, cliente o producto pedido no existe.
    NoExiste,
    /// El estado del documento no lo permite, o la versión enviada es anterior.
    Conflicto,
    /// Regla de negocio.
    Regla,
    /// Usuario o clave incorrectos.
    NoAutorizado,
}

/// Resultado explícito de una operación de negocio: no se usan excepciones para los rechazos.
public sealed class Resultado<T>
{
    Resultado(bool exito, T? valor, string? error, TipoError tipo) =>
        (Exito, Valor, Error, Tipo) = (exito, valor, error, tipo);

    [MemberNotNullWhen(true, nameof(Valor))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool Exito { get; }

    public T? Valor { get; }
    public string? Error { get; }

    /// Solo tiene sentido si la operación falló.
    public TipoError Tipo { get; }

    public static Resultado<T> Ok(T valor) => new(true, valor, null, default);

    /// Falla por una regla de negocio.
    public static Resultado<T> Falla(string error) => new(false, default, error, TipoError.Regla);

    public static Resultado<T> PeticionMala(string error) => new(false, default, error, TipoError.PeticionMala);
    public static Resultado<T> NoExiste(string error) => new(false, default, error, TipoError.NoExiste);

    /// La misma falla, con su mensaje y su tipo, para una operación que devuelve otra cosa.
    public Resultado<TOtro> ComoFalla<TOtro>() => Exito
        ? throw new InvalidOperationException("Solo una falla se puede convertir")
        : new Resultado<TOtro>(false, default, Error, Tipo);
    public static Resultado<T> Conflicto(string error) => new(false, default, error, TipoError.Conflicto);
    public static Resultado<T> NoAutorizado(string error) => new(false, default, error, TipoError.NoAutorizado);
}
