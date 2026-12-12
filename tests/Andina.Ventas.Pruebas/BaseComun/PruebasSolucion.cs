using System.Xml.Linq;

namespace Andina.Ventas.Pruebas.BaseComun;

/// CA-01 se comprueba con dotnet build; aquí se cuida la forma de la solución.
public class PruebasSolucion
{
    static readonly string Raiz = BuscarRaiz();

    static string BuscarRaiz()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Andina.Ventas.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No se encontró Andina.Ventas.slnx");
    }

    [Fact]
    public void CA01_LaSolucionTieneLosCuatroProyectos()
    {
        var proyectos = XDocument.Load(Path.Combine(Raiz, "Andina.Ventas.slnx"))
            .Descendants("Project").Select(p => Path.GetFileNameWithoutExtension((string)p.Attribute("Path")!));

        Assert.Equal(
            ["Andina.Ventas.Api", "Andina.Ventas.Dominio", "Andina.Ventas.Pruebas", "Andina.Ventas.Web"],
            proyectos.Order());
    }

    [Fact]
    public void CA01_ElDominioNoTienePaquetes()
    {
        var csproj = XDocument.Load(Path.Combine(Raiz, "src", "Andina.Ventas.Dominio", "Andina.Ventas.Dominio.csproj"));

        Assert.Empty(csproj.Descendants("PackageReference"));
    }
}
