using System.Data;
using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Acceso;

/// specs/acceso.md, parte API.
public class PruebasAcceso
{
    // MD5 en hexadecimal de «password».
    const string Clave = "password";
    const string ClaveGuardada = "5f4dcc3b5aa765d61d8327deb882cf99";

    // El rol 11 del taller, con las áreas repetidas como en los datos.
    const string SeccionesTaller = "512;768;2816;3072;3328;5632;5888;8192;8448;10752;11008;13312;15616;15872;16128";
    const string AreasTaller = "774;3073;3073;3074;3075;3076;3077;3080;3081;3081;3082;3329;8193";

    static Rol Rol(int id, string secciones, string areas, bool inactivo = false) => MapeoLegado.Rol(
        new FilaRol { Id = id, Role = "Ventas (taller)", Sections = secciones, Areas = areas, Inactive = inactivo });

    sealed class Usuarios : IRepositorioUsuarios
    {
        static Usuario Usuario(string login, int rol, bool inactivo = false) => MapeoLegado.Usuario(new FilaUsuario
        {
            UserId = login, RealName = "Mar&iacute;a P&eacute;rez", Password = ClaveGuardada, RoleId = rol,
            Inactive = inactivo,
        });

        readonly Usuario[] _usuarios =
        [
            Usuario("vendedor", 11),
            Usuario("alumno", 11, inactivo: true),
            Usuario("sinrol", 99),
            Usuario("rolinactivo", 12),
        ];

        readonly Rol[] _roles = [Rol(11, SeccionesTaller, AreasTaller), Rol(12, SeccionesTaller, AreasTaller, inactivo: true)];

        public Task<Usuario?> BuscarAsync(string usuario, CancellationToken ct = default) =>
            Task.FromResult(_usuarios.FirstOrDefault(u => u.Login.Equals(usuario, StringComparison.OrdinalIgnoreCase)));

        public Task<Rol?> RolAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(_roles.FirstOrDefault(r => r.Id == id));
    }

    sealed class Claves : IRepositorioClaves
    {
        readonly Dictionary<string, Andina.Ventas.Dominio.ClaveGuardada> _filas = [];

        public Task<Andina.Ventas.Dominio.ClaveGuardada?> BuscarAsync(string usuario, CancellationToken ct = default) =>
            Task.FromResult(_filas.GetValueOrDefault(usuario));

        public Task GuardarAsync(string usuario, Andina.Ventas.Dominio.ClaveGuardada clave, CancellationToken ct = default)
        {
            _filas[usuario] = clave;
            return Task.CompletedTask;
        }
    }

    static async Task<HttpResponseMessage> Entrar(object credenciales)
    {
        var api = new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Nuevo:Migrar", "false");
            b.UseSetting("Api:Clave", ApiDePrueba.Clave);
            b.UseSetting("Claves:Firma", ApiDePrueba.Firma);
            b.UseSetting("ConnectionStrings:Legado", "Server=127.0.0.1;Port=1;Database=fa_legado;Connection Timeout=2");
            b.UseSetting("ConnectionStrings:Nuevo", "Server=127.0.0.1;Port=1;Database=andina_nuevo;Connection Timeout=2");
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton<IRepositorioUsuarios, Usuarios>();
                s.AddSingleton<IRepositorioClaves, Claves>();
            });
        }).CreateClient().ConClave();

        return await api.PostAsJsonAsync("/api/sesion", credenciales);
    }

    static async Task Rechaza(string usuario, string clave)
    {
        var respuesta = await Entrar(new { usuario, clave });
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("Usuario o clave incorrectos", cuerpo.GetProperty("error").GetString());
    }

    [Fact]
    public async Task CA01_UsuarioActivoConSuClave_DevuelveNombreRolMenuYAcciones()
    {
        var respuesta = await Entrar(new { usuario = "vendedor", clave = Clave });
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(["usuario", "nombre", "rol", "menu", "acciones"], cuerpo.EnumerateObject().Select(p => p.Name));
        Assert.Equal("vendedor", cuerpo.GetProperty("usuario").GetString());
        Assert.Equal("María Pérez", cuerpo.GetProperty("nombre").GetString());
        Assert.Equal("Ventas (taller)", cuerpo.GetProperty("rol").GetString());
        Assert.Equal(["inicio", "clientes", "productos", "pedidos", "facturas"],
            cuerpo.GetProperty("menu").EnumerateArray().Select(m => m.GetString()));
        Assert.Equal(["entregar", "facturar"], cuerpo.GetProperty("acciones").EnumerateArray().Select(a => a.GetString()));
    }

    [Theory]
    [InlineData("""{ "usuario": "vendedor" }""")]
    [InlineData("""{ "clave": "password" }""")]
    [InlineData("{}")]
    public async Task CA01_SinUsuarioOSinClave_Responde400(string json)
    {
        var respuesta = await Entrar(JsonSerializer.Deserialize<JsonElement>(json));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("otra")]
    [InlineData("")]
    [InlineData(ClaveGuardada)]
    public Task CA02_ClaveQueNoEsLaSuya_Responde401(string clave) => Rechaza("vendedor", clave);

    [Fact]
    public Task CA03_UsuarioQueNoExiste_Responde401ConElMismoMensaje() => Rechaza("nadie", Clave);

    [Fact]
    public Task CA04_UsuarioInactivoConSuClave_Responde401() => Rechaza("alumno", Clave);

    [Theory]
    [InlineData(ClaveGuardada, true)]
    [InlineData("5F4DCC3B5AA765D61D8327DEB882CF99", true)]
    [InlineData("5f4dcc3b5aa765d61d8327deb882cf98", false)]
    [InlineData("", false)]
    public void CA05_LaClaveSeComparaPorSuMd5(string guardada, bool coincide) =>
        Assert.Equal(coincide, new Usuario("u", "n", guardada, rolId: 1, inactivo: false).ClaveCorrecta(Clave));

    [Fact]
    public void CA06_ElRolDelTallerVeLasCincoOpcionesYLasDosAcciones()
    {
        var rol = Rol(11, SeccionesTaller, AreasTaller);

        Assert.Equal(["inicio", "clientes", "productos", "pedidos", "facturas"], rol.Menu());
        Assert.Equal(["entregar", "facturar"], rol.Acciones());
    }

    [Theory]
    // Sin la sección 3072 no cuenta ningún área de ventas; sin el área 3077 solo se pierde facturar.
    [InlineData("512;768", AreasTaller, "inicio", "")]
    [InlineData(SeccionesTaller, "3074;3075;3076", "inicio,clientes,productos,pedidos", "entregar")]
    [InlineData("", "", "inicio", "")]
    public void CA07_SinLaSeccionOSinElArea_NoHayFacturas(string secciones, string areas, string menu, string acciones)
    {
        var rol = Rol(1, secciones, areas);

        Assert.Equal(menu.Split(','), rol.Menu());
        Assert.Equal(acciones.Split(',', StringSplitOptions.RemoveEmptyEntries), rol.Acciones());
    }

    [Theory]
    [InlineData("sinrol")]
    [InlineData("rolinactivo")]
    public Task CA08_RolInexistenteOInactivo_Responde401(string usuario) => Rechaza(usuario, Clave);

    // El adaptador real, sin base: se anota cada orden que habría ido al legado y se responde sin filas.
    [Fact]
    public async Task CA09_EntrarSoloHaceConsultas()
    {
        var espia = new EspiaDeOrdenes();
        await using var legado = new LegadoContext(new DbContextOptionsBuilder<LegadoContext>()
            .UseMySql("Server=no-existe;Database=fa_legado", new MySqlServerVersion(new Version(8, 0, 36)))
            .AddInterceptors(espia, new SinConexion())
            .Options, "0_");
        var repositorio = new RepositorioUsuarios(legado);

        await new ServicioAcceso(repositorio, new Claves(), new HasherClaves(new ConfigurationBuilder().AddInMemoryCollection([new("Claves:Firma", ApiDePrueba.Firma)]).Build())).EntrarAsync("vendedor", Clave);
        await repositorio.RolAsync(11);

        Assert.Equal(2, espia.Ordenes.Count);
        Assert.All(espia.Ordenes, sql => Assert.StartsWith("SELECT", sql.TrimStart()));
        Assert.Contains("`0_users`", espia.Ordenes[0]);
        Assert.Contains("`0_security_roles`", espia.Ordenes[1]);
    }

    sealed class SinConexion : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection,
            ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(InterceptionResult.Suppress());
    }

    sealed class EspiaDeOrdenes : DbCommandInterceptor
    {
        public List<string> Ordenes { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Ordenes.Add(command.CommandText);
            return ValueTask.FromResult(InterceptionResult<DbDataReader>.SuppressWithResult(new DataTable().CreateDataReader()));
        }
    }
}
