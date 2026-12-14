using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasClientes : ContextoPantalla
{
    public PruebasClientes() => Api.Clientes.AddRange([
        new("1", "Comercial Norte", "Mayorista", 0m, false, false),
        new("2", "Distribuidora Sur", "Mayorista", 0.05m, false, false),
        new("3", "Ferretería & Pinturas", "Minorista", 0m, false, false),
        new("4", "Fundación Ayuda", "Minorista", 0m, true, false),
        new("5", "La Ferre Express", "Minorista", 0m, false, true),
        new("6", "Librería Central", "Minorista", 0m, false, false),
        new("7", "Papelería Andes", "Minorista", 0m, false, false),
        new("CF-08", "Consumidor final", "Minorista", 0m, false, false),
    ]);

    static IEnumerable<string> Codigos(IRenderedComponent<ListaClientes> cut) =>
        cut.FindAll("[data-prueba='tabla-clientes'] tbody tr td:first-child").Select(td => td.TextContent.Trim());

    [Fact]
    public void CAP03_BuscarFiltraPorNombreSinVolverALlamarAlApi()
    {
        var cut = Render<ListaClientes>();
        Assert.Equal(8, Codigos(cut).Count());

        cut.Find("[data-prueba='buscar']").Input("ferre");

        Assert.Equal(["3", "5"], Codigos(cut));
        Assert.Equal(1, Api.Veces("GET /api/clientes"));
        Assert.Single(Api.Llamadas);
    }

    [Fact]
    public void CAP03_BuscarTambienFiltraPorCodigo()
    {
        var cut = Render<ListaClientes>();

        cut.Find("[data-prueba='buscar']").Input("cf-0");

        Assert.Equal(["CF-08"], Codigos(cut));
    }

    [Fact]
    public void CAP03_ExentosYBloqueadosLlevanSuInsignia()
    {
        var cut = Render<ListaClientes>();

        var filas = cut.FindAll("[data-prueba='tabla-clientes'] tbody tr");
        Assert.Contains("Exento", filas[3].TextContent);
        Assert.Contains("Bloqueado", filas[4].TextContent);
        Assert.DoesNotContain("Exento", filas[0].TextContent);
        Assert.DoesNotContain("Bloqueado", filas[0].TextContent);
        Assert.Contains("Mayorista", filas[1].TextContent);
        Assert.Contains("5 %", filas[1].TextContent);
    }

    [Fact]
    public void CAP12_ElBuscadorTieneSuLabel()
    {
        var cut = Render<ListaClientes>();

        Formularios.Revisar(cut.Nodes);
        Assert.Equal("buscar", cut.Find("label").GetAttribute("for"));
    }

    [Fact]
    public void CAP03_SinCoincidenciasMuestraElEstadoVacio()
    {
        var cut = Render<ListaClientes>();

        cut.Find("[data-prueba='buscar']").Input("zzz");

        Assert.Contains("Ningún cliente coincide con la búsqueda. Borra el texto para verlos todos.", cut.Markup);
    }
}
