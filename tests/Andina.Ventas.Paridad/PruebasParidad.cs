using System.Globalization;

namespace Andina.Ventas.Paridad;

public sealed record Campo(string Nombre, string Legado, string Nuevo, string Esperado, string Veredicto)
{
    public bool Ok => Veredicto != "DIFERENTE";
}

public sealed record Comparacion(string Escenario, List<Campo> Campos);

/// Mismo escenario en el legado y en el sistema nuevo; compara resultados de negocio y tiempo.
/// Se corre con: dotnet test tests/Andina.Ventas.Paridad -e PARIDAD_FRENTE=facturas
/// En pantallas, además, imprime el pedido y la factura en los dos sistemas y guarda los PDF en paridad-resultados/impresion/.
/// No hace falta reiniciar las bases entre corridas: el nuevo numera desde el mayor de los dos sistemas.
[Collection("paridad")]
public sealed class PruebasParidad(Entorno entorno)
{
    public static TheoryData<string> Escenarios()
    {
        var datos = new TheoryData<string>();
        foreach (var e in Json.Leer<ArchivoEscenarios>("escenarios.json").Escenarios) datos.Add(e.Id);
        return datos;
    }

    [Theory]
    [MemberData(nameof(Escenarios))]
    public async Task Legado_y_nuevo_dan_el_mismo_resultado(string id)
    {
        Assert.True(entorno.ErrorInicio is null, entorno.ErrorInicio);
        var e = Json.Leer<ArchivoEscenarios>("escenarios.json").Escenarios.Single(x => x.Id == id);
        Assert.True(e.Completo, $"{id}: completa cliente, productos y valores aceptados en escenarios.json (bloque 6).");

        // Primero el nuevo y después el legado: el nuevo calcula su número desde el último del legado.
        var nuevo = entorno.Web is { } web ? await web.FacturarAsync(e) : await entorno.Nuevo.FacturarAsync(e);
        var legado = await entorno.Legado.FacturaDirectaAsync(e);

        var campos = new List<Campo>
        {
            Dinero("subtotal", legado.Subtotal, nuevo.Subtotal, e),
            Dinero("iva", legado.Iva, nuevo.Iva, e),
            Dinero("total", legado.Total, nuevo.Total, e),
        };
        if (entorno.Cfg.ComparaFactura)
        {
            campos.Add(Texto("número de factura", legado.NumeroFactura, nuevo.NumeroFactura));
            campos.Add(Texto("estado del pedido", legado.EstadoPedido, nuevo.EstadoPedido));
        }
        var limite = entorno.Cfg.LimiteMs;
        campos.Add(new Campo("tiempo (ms)", legado.Milisegundos.ToString(), nuevo.Milisegundos.ToString(),
            $"≤ {limite}", nuevo.Milisegundos <= limite ? "igual o mejor" : "DIFERENTE"));

        // En pantallas también se imprime: el pedido y la factura, en los dos sistemas (CA-P14 y CA-P15).
        if (entorno.Web is { } w)
        {
            var carpeta = Path.Combine(entorno.Cfg.CarpetaResultados, "impresion");
            foreach (var tipo in new[] { "pedido", "factura" })
            {
                var l = await entorno.Legado.ImprimirAsync(tipo, legado, e, carpeta);
                var n = await w.ImprimirAsync(tipo, nuevo, legado.NombreCliente, e, carpeta);
                campos.Add(new Campo($"{tipo} impreso", l.ToString(), n.ToString(), "completo",
                    l.Ok && n.Ok ? "igual" : "DIFERENTE"));
            }
        }

        entorno.Informe.Add(new Comparacion(e.Id, campos));
        var fallas = campos.Where(c => !c.Ok).Select(c => $"{c.Nombre}: legado {c.Legado}, nuevo {c.Nuevo}, esperado {c.Esperado}");
        Assert.True(!fallas.Any(), $"{e}: " + string.Join("; ", fallas));
    }

    static Campo Dinero(string nombre, decimal legado, decimal nuevo, Escenario e)
    {
        var aceptado = e.Aceptadas is not null && e.Aceptadas.TryGetValue(nombre, out var v) && v is not null ? v : null;
        var esperado = aceptado ?? legado;
        var veredicto = nuevo != esperado ? "DIFERENTE"
            : aceptado is not null && aceptado != legado ? "diferencia aceptada" : "igual";
        return new Campo(nombre, F(legado), F(nuevo), F(esperado), veredicto);
    }

    static Campo Texto(string nombre, string? legado, string? nuevo) =>
        new(nombre, legado ?? "-", nuevo ?? "-", legado ?? "-", legado == nuevo ? "igual" : "DIFERENTE");

    static string F(decimal d) => d.ToString("0.00", CultureInfo.InvariantCulture);
}
