using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Acceso;

/// specs/acceso.md, claves con sal: CA-23, CA-24, CA-25 y CA-27.
public sealed class PruebasClavesConSal : IDisposable
{
    const string Clave = "clave-de-ana";

    static string Md5(string clave) => Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(clave)));

    static bool EsHashDe(string hash, string valor) =>
        new PasswordHasher<object>().VerifyHashedPassword(new(), hash, valor) != PasswordVerificationResult.Failed;

    /// 0_users y 0_security_roles. Se puede cambiar una clave desde la prueba, como lo haría el legado.
    sealed class Legado : IRepositorioUsuarios
    {
        public Dictionary<string, (string Password, int Rol, bool Inactivo)> Filas { get; } =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["ana"] = (Md5(Clave), 11, false),
                ["luis"] = (Md5(Clave), 11, false),
                ["inactiva"] = (Md5(Clave), 11, true),
                ["rolinactivo"] = (Md5(Clave), 12, false),
            };

        public Task<Usuario?> BuscarAsync(string usuario, CancellationToken ct = default)
        {
            var login = Filas.Keys.FirstOrDefault(k => k.Equals(usuario, StringComparison.OrdinalIgnoreCase));
            if (login is null) return Task.FromResult<Usuario?>(null);
            var f = Filas[login];
            return Task.FromResult<Usuario?>(new Usuario(login, login, f.Password, f.Rol, f.Inactivo));
        }

        public Task<Rol?> RolAsync(int id, CancellationToken ct = default) =>
            Task.FromResult<Rol?>(new Rol(id, "Ventas", Inactivo: id == 12, new HashSet<int>(), new HashSet<int>()));
    }

    /// La tabla nueva de andina_nuevo.
    sealed class Claves : IRepositorioClaves
    {
        public Dictionary<string, ClaveGuardada> Filas { get; } = [];
        public int Intentos { get; private set; }
        public bool FallaAlGuardar { get; set; }
        public bool FallaAlLeer { get; set; }

        public Task<ClaveGuardada?> BuscarAsync(string usuario, CancellationToken ct = default) => FallaAlLeer
            ? throw new InvalidOperationException("andina_nuevo no responde")
            : Task.FromResult(Filas.GetValueOrDefault(usuario));

        public Task GuardarAsync(string usuario, ClaveGuardada clave, CancellationToken ct = default)
        {
            Intentos++;
            if (FallaAlGuardar) throw new InvalidOperationException("andina_nuevo no responde");
            Filas[usuario] = clave;
            return Task.CompletedTask;
        }
    }

    readonly Legado _legado = new();
    readonly Claves _claves = new();
    readonly WebApplicationFactory<LegadoContext> _fabrica;
    readonly HttpClient _api;

    public PruebasClavesConSal()
    {
        _fabrica = new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Nuevo:Migrar", "false");
            b.UseSetting("Api:Clave", ApiDePrueba.Clave);
            b.UseSetting("Claves:Firma", ApiDePrueba.Firma);
            b.UseSetting("ConnectionStrings:Legado", "Server=127.0.0.1;Port=1;Database=fa_legado;Connection Timeout=2");
            b.UseSetting("ConnectionStrings:Nuevo", "Server=127.0.0.1;Port=1;Database=andina_nuevo;Connection Timeout=2");
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton<IRepositorioUsuarios>(_legado);
                s.AddSingleton<IRepositorioClaves>(_claves);
            });
        });
        _api = _fabrica.CreateClient().ConClave();
    }

    public void Dispose()
    {
        _api.Dispose();
        _fabrica.Dispose();
    }

    async Task<HttpStatusCode> Entrar(string usuario, string clave) =>
        (await _api.PostAsJsonAsync("/api/sesion", new { usuario, clave })).StatusCode;

    [Fact]
    public async Task CA23_ElPrimerLoginCorrecto_GuardaUnHashConSal()
    {
        Assert.Equal(HttpStatusCode.OK, await Entrar("ANA", Clave));

        // Con el user_id como está en el legado, no como se escribió al entrar.
        var (usuario, guardada) = Assert.Single(_claves.Filas);
        Assert.Equal("ana", usuario);
        Assert.True(EsHashDe(guardada.Hash, Clave));
        foreach (var valor in (string[])[guardada.Hash, guardada.HuellaLegado])
        {
            Assert.DoesNotContain(Clave, valor);
            Assert.DoesNotContain(Md5(Clave), valor, StringComparison.OrdinalIgnoreCase);
        }

        // La misma clave en otro usuario da otro hash.
        Assert.Equal(HttpStatusCode.OK, await Entrar("luis", Clave));
        Assert.NotEqual(guardada.Hash, _claves.Filas["luis"].Hash);
        Assert.NotEqual(guardada.HuellaLegado, _claves.Filas["luis"].HuellaLegado);

        // Un 401 no guarda nada, sea por lo que sea.
        _claves.Filas.Clear();
        var antes = _claves.Intentos;
        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar("ana", "otra"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar("inactiva", Clave));
        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar("rolinactivo", Clave));
        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar("nadie", Clave));
        Assert.Equal(antes, _claves.Intentos);

        // Si falla el guardado entra igual, y lo reintenta la vez siguiente.
        _claves.FallaAlGuardar = true;
        Assert.Equal(HttpStatusCode.OK, await Entrar("ana", Clave));
        Assert.Empty(_claves.Filas);
        _claves.FallaAlGuardar = false;
        Assert.Equal(HttpStatusCode.OK, await Entrar("ana", Clave));
        Assert.Single(_claves.Filas);
    }

    // «Dos primeros logins a la vez dejan una sola fila»: lo garantiza la llave primaria, creada por la migración.
    [Fact]
    public void CA23_LaTablaTieneUnaFilaPorUsuario_YSuMigracion()
    {
        using var nuevo = new NuevoContext(new DbContextOptionsBuilder<NuevoContext>()
            .UseMySql("Server=no-existe;Database=andina_nuevo", new MariaDbServerVersion(new Version(10, 4, 32)))
            .Options);

        var tabla = nuevo.Model.GetEntityTypes().SingleOrDefault(t => t.GetTableName() == "clave_usuario");

        Assert.NotNull(tabla);
        Assert.Equal(["Usuario"], tabla.FindPrimaryKey()!.Properties.Select(p => p.Name));
        Assert.Contains(nuevo.Database.GetMigrations(), m => m.EndsWith("_ClavesUsuario"));
        Assert.False(nuevo.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task CA24_ConHash_SeValidaSoloContraElHash()
    {
        Assert.Equal(HttpStatusCode.OK, await Entrar("ana", Clave));
        // Se cambia solo el hash: el MD5 del legado sigue siendo el de Clave.
        Assert.Single(_claves.Filas);
        var ana = await _legado.BuscarAsync("ana");
        _claves.Filas["ana"] = ana!.Guardar(new PasswordHasher<object>().HashPassword(new(), "la-del-hash"),
            _fabrica.Services.GetRequiredService<IHasherClaves>());

        Assert.Equal(HttpStatusCode.OK, await Entrar("ana", "la-del-hash"));

        var conMd5 = await _api.PostAsJsonAsync("/api/sesion", new { usuario = "ana", clave = Clave });
        Assert.Equal(HttpStatusCode.Unauthorized, conMd5.StatusCode);
        Assert.Equal("Usuario o clave incorrectos",
            (await conMd5.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());

        // inactive se sigue leyendo del legado.
        _legado.Filas["ana"] = _legado.Filas["ana"] with { Inactivo = true };
        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar("ana", "la-del-hash"));
    }

    [Fact]
    public async Task CA24_SiLaTablaDeHashesNoSePuedeLeer_NoSeEntra()
    {
        _claves.FallaAlLeer = true;

        Assert.Equal(HttpStatusCode.InternalServerError, await Entrar("ana", Clave));
    }

    [Fact]
    public async Task CA25_LaUnicaEscrituraEsLaDelHash_YElLegadoQuedaIgual()
    {
        var antes = _legado.Filas.ToDictionary();

        Assert.Equal(HttpStatusCode.OK, await Entrar("ana", Clave));
        Assert.Equal(1, _claves.Intentos);
        Assert.Equal(HttpStatusCode.OK, await Entrar("ana", Clave));
        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar("ana", "otra"));

        Assert.Equal(1, _claves.Intentos);
        Assert.Equal(antes, _legado.Filas);
        // El contexto del legado no admite guardar, se le pida lo que se le pida.
        using var legado = new LegadoContext(new DbContextOptionsBuilder<LegadoContext>()
            .UseMySql("Server=no-existe;Database=fa_legado", new MySqlServerVersion(new Version(8, 0, 36)))
            .Options, "0_");
        Assert.ThrowsAny<Exception>(() => legado.SaveChanges());
    }

    [Fact]
    public async Task CA27_SiLaClaveCambiaEnElLegado_ElHashDejaDeValer()
    {
        Assert.Equal(HttpStatusCode.OK, await Entrar("ana", Clave));
        var vieja = Assert.Single(_claves.Filas).Value;

        _legado.Filas["ana"] = _legado.Filas["ana"] with { Password = Md5("clave-nueva") };

        // La anterior deja de entrar, aunque su hash siga guardado.
        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar("ana", Clave));
        Assert.Equal(HttpStatusCode.OK, await Entrar("ana", "clave-nueva"));

        var nueva = Assert.Single(_claves.Filas).Value;
        Assert.True(EsHashDe(nueva.Hash, "clave-nueva"));
        Assert.NotEqual(vieja.HuellaLegado, nueva.HuellaLegado);
        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar("ana", Clave));
    }
}
