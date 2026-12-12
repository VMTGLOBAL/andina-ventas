using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Acceso;

/// Usuarios ficticios y claves generadas en cada corrida: no hay credenciales del legado.
public class PruebasAcceso
{
    const string Rechazo = """{"error":"Usuario o clave incorrectos"}""";

    static readonly string Clave = Guid.NewGuid().ToString("N");

    static string Md5(string texto) => Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(texto)));

    /// El rol «Ventas (taller)» con las secciones y áreas del inventario, repetidas incluidas.
    static FilaRol VentasTaller(int id = 11, bool inactivo = false, string? secciones = null, string? areas = null) => new()
    {
        Id = id,
        Role = "Ventas (taller)",
        Sections = secciones ?? "512;768;2816;3072;3328;5632;5888;8192;8448;10752;11008;13312;15616;15872;16128",
        Areas = areas ?? "3073;3073;3074;3075;3076;3077;3080;3081;3081;3082",
        Inactive = inactivo,
    };

    static FilaUsuario Fila(string login, int rol = 11, bool inactivo = false) => new()
    {
        Id = 1,
        UserId = login,
        Password = Md5(Clave),
        RealName = "Vendedora de Prueba &amp; Cía.",
        RoleId = rol,
        Inactive = inactivo,
    };

    sealed class Doble : IRepositorioUsuarios
    {
        readonly FilaUsuario[] usuarios =
        [
            Fila("vendedora"),
            Fila("de.baja", inactivo: true),
            Fila("sin.rol", rol: 99),
            Fila("rol.inactivo", rol: 12),
        ];
        readonly FilaRol[] roles = [VentasTaller(), VentasTaller(12, inactivo: true)];

        public Task<Usuario?> BuscarAsync(string usuario, CancellationToken ct = default) =>
            Task.FromResult(usuarios.Where(u => u.UserId == usuario).Select(MapeoLegado.Usuario).FirstOrDefault());

        public Task<RolUsuario?> RolAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(roles.Where(r => r.Id == id).Select(MapeoLegado.Rol).FirstOrDefault());
    }

    static HttpClient Api() => new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
    {
        b.UseSetting("Nuevo:Migrar", "false");
        b.ConfigureTestServices(s => s.AddSingleton<IRepositorioUsuarios>(new Doble()));
    }).CreateClient();

    static async Task<(HttpStatusCode, string)> Entrar(object cuerpo)
    {
        var respuesta = await Api().PostAsJsonAsync("/api/sesion", cuerpo);
        return (respuesta.StatusCode, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CA01_UsuarioActivoConSuClave_200ConSusDatosMenuYAcciones()
    {
        var (codigo, cuerpo) = await Entrar(new { usuario = "vendedora", clave = Clave });

        Assert.Equal(HttpStatusCode.OK, codigo);
        var sesion = JsonDocument.Parse(cuerpo).RootElement;
        Assert.Equal(["usuario", "nombre", "rol", "menu", "acciones"], sesion.EnumerateObject().Select(p => p.Name));
        Assert.Equal("vendedora", sesion.GetProperty("usuario").GetString());
        Assert.Equal("Vendedora de Prueba & Cía.", sesion.GetProperty("nombre").GetString());
        Assert.Equal("Ventas (taller)", sesion.GetProperty("rol").GetString());
    }

    [Fact]
    public async Task CA02_ClaveQueNoEsLaSuya_401()
    {
        Assert.Equal((HttpStatusCode.Unauthorized, Rechazo), await Entrar(new { usuario = "vendedora", clave = Clave + "x" }));
    }

    [Theory]
    [InlineData("nadie")]
    [InlineData("")]
    public async Task CA03_UsuarioQueNoExiste_401ConElMismoMensaje(string usuario)
    {
        Assert.Equal((HttpStatusCode.Unauthorized, Rechazo), await Entrar(new { usuario, clave = Clave }));
    }

    [Fact]
    public async Task CA04_UsuarioInactivoConSuClave_401ConElMismoMensaje()
    {
        Assert.Equal((HttpStatusCode.Unauthorized, Rechazo), await Entrar(new { usuario = "de.baja", clave = Clave }));
    }

    [Theory]
    [InlineData("900150983cd24fb0d6963f7d28e17f72")] // MD5 de «abc», vector del estándar
    [InlineData("900150983CD24FB0D6963F7D28E17F72")]
    public void CA05_LaClaveCoincideConSuMd5_SinDistinguirMayusculas(string guardado)
    {
        var usuario = new Usuario("x", "x", guardado, 1, Inactivo: false);

        Assert.True(usuario.ClaveEs("abc"));
        Assert.False(usuario.ClaveEs("ABC"));
        Assert.False(usuario.ClaveEs(""));
    }

    [Fact]
    public async Task CA06_ElRolVentasTaller_VeTodoElMenuYSusDosAcciones()
    {
        var (_, cuerpo) = await Entrar(new { usuario = "vendedora", clave = Clave });
        var sesion = JsonDocument.Parse(cuerpo).RootElement;

        Assert.Equal("""["inicio","clientes","productos","pedidos","facturas"]""", sesion.GetProperty("menu").GetRawText());
        Assert.Equal("""["entregar","facturar"]""", sesion.GetProperty("acciones").GetRawText());
    }

    [Fact]
    public void CA07_SinLaSeccion3072_NoCuentaNingunaDeSusAreas()
    {
        var rol = MapeoLegado.Rol(VentasTaller(secciones: "512;768;8192"));

        Assert.Equal(["inicio"], MenuPorRol.Menu(rol));
        Assert.Empty(MenuPorRol.Acciones(rol));
    }

    [Fact]
    public void CA07_SinElArea3077_NoVeFacturasNiFacturar()
    {
        var rol = MapeoLegado.Rol(VentasTaller(areas: "3074;3075;3076"));

        Assert.Equal(["inicio", "clientes", "productos", "pedidos"], MenuPorRol.Menu(rol));
        Assert.Equal(["entregar"], MenuPorRol.Acciones(rol));
    }

    [Theory]
    [InlineData("sin.rol")]
    [InlineData("rol.inactivo")]
    public async Task CA08_RolQueNoExisteOInactivo_401ConElMismoMensaje(string usuario)
    {
        Assert.Equal((HttpStatusCode.Unauthorized, Rechazo), await Entrar(new { usuario, clave = Clave }));
    }

    static LegadoContext Legado() => new(new DbContextOptionsBuilder<LegadoContext>()
        .UseMySql("Server=no-existe;Database=fa_legado", new MySqlServerVersion(new Version(8, 0, 36)))
        .Options, "0_");

    [Fact]
    public void CA09_LosUsuariosSeLeenDelLegadoSinPoderEscribirlos()
    {
        using var contexto = Legado();
        var usuarios = contexto.Model.FindEntityType(typeof(FilaUsuario))!;

        Assert.Equal("0_users", usuarios.GetTableName());
        Assert.Equal("0_security_roles", contexto.Model.FindEntityType(typeof(FilaRol))!.GetTableName());
        // La fecha de la última visita, que el legado escribe al entrar, ni se mapea.
        Assert.DoesNotContain(usuarios.GetProperties(), p => p.GetColumnName() == "last_visit_date");
        var fila = Fila("vendedora");
        contexto.Attach(fila);
        contexto.Entry(fila).State = EntityState.Modified;
        Assert.Equal("El legado es de solo lectura", Assert.Throws<InvalidOperationException>(() => contexto.SaveChanges()).Message);
    }

    [Theory]
    [InlineData("""{"usuario":"vendedora"}""")]
    [InlineData("""{"clave":"x"}""")]
    [InlineData("{}")]
    public async Task CA01_PeticionSinUsuarioOSinClave_400(string cuerpo)
    {
        var respuesta = await Api().PostAsync("/api/sesion", new StringContent(cuerpo, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("""{"error":"Falta el usuario o la clave"}""", await respuesta.Content.ReadAsStringAsync());
    }
}
