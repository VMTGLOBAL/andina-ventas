using Andina.Ventas.Web.Components.Pantallas;
using Andina.Ventas.Web.Servicios;
using Bunit;

namespace Andina.Ventas.Pruebas.Pantallas;

public class PruebasClientes : PruebaPantalla
{
    public PruebasClientes() => Api.Clientes.AddRange(
    [
        new("1", "Ferretería El Tornillo Feliz Cía. Ltda.", "Mayorista", 0m, false, false),
        new("2", "Distribuidora Los Andes S.A.", "Mayorista", 0.05m, false, false),
        new("3", "María José Ñaupari", "Minorista", 0m, false, false),
        new("4", "Fundación Manos Unidas", "Minorista", 0m, true, false),
        new("5", "Comercial La Economía", "Minorista", 0m, false, true),
        new("6", "FERREMUNDO", "Minorista", 0m, false, true),
        new("7", "Juan Pérez", "Minorista", 0m, false, false),
        new("18", "Librería Central", "Minorista", 0m, false, false),
    ]);

    static IEnumerable<string> Codigos(IRenderedComponent<Clientes> vista) =>
        vista.FindAll($"{P("tabla-clientes")} tbody tr").Select(f => f.Children[0].TextContent.Trim());

    static IEnumerable<string> Insignias(IRenderedComponent<Clientes> vista, string codigo) =>
        vista.FindAll($"{P("tabla-clientes")} tbody tr")
            .Single(f => f.Children[0].TextContent.Trim() == codigo)
            .QuerySelectorAll(".insignia").Select(i => i.TextContent.Trim());

    [Fact]
    public void CAP03_BuscarFiltraPorNombreOCodigoSinVolverAlApi()
    {
        var vista = Render<Clientes>();
        Assert.Equal(8, Codigos(vista).Count());

        vista.Find(P("buscar")).Input("ferre");
        Assert.Equal(["1", "6"], Codigos(vista));

        vista.Find(P("buscar")).Input("18");
        Assert.Equal(["18"], Codigos(vista));

        vista.Find(P("buscar")).Input("zzz");
        Assert.Empty(Codigos(vista));
        Assert.Contains("Ningún cliente coincide con la búsqueda. Borra el texto para verlos todos.", vista.Markup);

        vista.Find(P("buscar")).Input("");
        Assert.Equal(8, Codigos(vista).Count());
        Assert.Equal(["clientes"], Api.Llamadas);
    }

    [Fact]
    public void CAP03_LosExentosYBloqueadosLlevanSuInsignia()
    {
        var vista = Render<Clientes>();

        Assert.Equal(["Exento"], Insignias(vista, "4"));
        Assert.Equal(["Bloqueado"], Insignias(vista, "5"));
        Assert.Empty(Insignias(vista, "1"));
    }
}
