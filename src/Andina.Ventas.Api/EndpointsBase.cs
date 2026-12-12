using Andina.Ventas.Dominio;

namespace Andina.Ventas.Api;

/// Rutas de la base común (docs/contrato-api.md). Solo traducen HTTP ↔ Dominio.
public static class EndpointsBase
{
    record ClienteDto(string Codigo, string Nombre, string Lista, decimal Descuento, bool Exento, bool Bloqueado)
    {
        public static ClienteDto De(Cliente c) => new(c.Codigo, c.Nombre, c.Lista.Nombre, c.Descuento, c.Exento, c.Bloqueado);
    }

    record ProductoDto(string Codigo, string Descripcion, decimal TarifaIva)
    {
        public static ProductoDto De(Producto p) => new(p.Codigo, p.Descripcion, p.TarifaIva);
    }

    static IResult NoExiste(string mensaje) => Results.NotFound(new { error = mensaje });
    static IResult Mala(string mensaje) => Results.BadRequest(new { error = mensaje });

    public static void MapearBaseComun(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        // CA-13
        api.MapGet("/salud", async (IComprobadorBases bases, CancellationToken ct) =>
        {
            var estado = await bases.ComprobarAsync(ct);
            static string Texto(bool responde) => responde ? "ok" : "error";
            return Results.Json(
                new { legado = Texto(estado.Legado), nuevo = Texto(estado.Nuevo) },
                statusCode: estado.Legado && estado.Nuevo ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        });

        // CA-09
        api.MapGet("/clientes", async (IRepositorioClientes repo, CancellationToken ct) =>
            Results.Ok((await repo.TodosAsync(ct)).Select(ClienteDto.De)));

        api.MapGet("/clientes/{codigo}", async (string codigo, IRepositorioClientes repo, CancellationToken ct) =>
            await repo.BuscarAsync(codigo, ct) is { } cliente
                ? Results.Ok(ClienteDto.De(cliente))
                : NoExiste("El cliente no existe"));

        api.MapGet("/productos", async (IRepositorioProductos repo, CancellationToken ct) =>
            Results.Ok((await repo.TodosAsync(ct)).Select(ProductoDto.De)));

        api.MapGet("/productos/{codigo}", async (string codigo, IRepositorioProductos repo, CancellationToken ct) =>
            await repo.BuscarAsync(codigo, ct) is { } producto
                ? Results.Ok(ProductoDto.De(producto))
                : NoExiste("El producto no existe"));

        api.MapGet("/precios", async (string? producto, string? lista, IRepositorioProductos productos,
            IRepositorioListas listas, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(producto)) return Mala("Falta el producto");
            if (lista?.ToLowerInvariant() is not ("minorista" or "mayorista"))
                return Mala("La lista de precios debe ser minorista o mayorista");

            if (await productos.BuscarAsync(producto, ct) is not { } encontrado) return NoExiste("El producto no existe");
            if (await listas.BuscarPorNombreAsync(lista, ct) is not { } precios) return NoExiste("La lista de precios no existe");

            return CalculadoraIva.Precio(encontrado, precios) is { } precio
                ? Results.Ok(precio)
                : NoExiste("El producto no tiene precio");
        });
    }
}
