using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Andina.Ventas.Api.Datos;
using Andina.Ventas.Dominio;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Andina.Ventas.Pruebas.Acceso;

/// specs/acceso.md, CA-28: escribir en clave_usuario no basta para entrar como otro.
public sealed class PruebasClavesFirmadas : IDisposable
{
    const string Real = "clave-real-de-admin";
    const string DelAtacante = "clave-del-atacante";

    static readonly string Md5Real = Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(Real)));

    static string Pbkdf2(string valor) => new PasswordHasher<object>().HashPassword(new(), valor);

    sealed class Legado : IRepositorioUsuarios
    {
        public Task<Usuario?> BuscarAsync(string usuario, CancellationToken ct = default) =>
            Task.FromResult<Usuario?>(usuario == "admin" ? new Usuario("admin", "Admin", Md5Real, 1, inactivo: false) : null);

        public Task<Rol?> RolAsync(int id, CancellationToken ct = default) =>
            Task.FromResult<Rol?>(new Rol(id, "Admin", Inactivo: false, new HashSet<int>(), new HashSet<int>()));
    }

    sealed class Claves : IRepositorioClaves
    {
        public Dictionary<string, ClaveGuardada> Filas { get; } = [];

        public Task<ClaveGuardada?> BuscarAsync(string usuario, CancellationToken ct = default) =>
            Task.FromResult(Filas.GetValueOrDefault(usuario));

        public Task GuardarAsync(string usuario, ClaveGuardada clave, CancellationToken ct = default)
        {
            Filas[usuario] = clave;
            return Task.CompletedTask;
        }
    }

    readonly Claves _claves = new();
    readonly WebApplicationFactory<LegadoContext> _fabrica;
    readonly HttpClient _api;

    public PruebasClavesFirmadas()
    {
        _fabrica = Fabrica(ApiDePrueba.Firma);
        _api = _fabrica.CreateClient().ConClave();
    }

    WebApplicationFactory<LegadoContext> Fabrica(string firma) =>
        new WebApplicationFactory<LegadoContext>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Nuevo:Migrar", "false");
            b.UseSetting("Api:Clave", ApiDePrueba.Clave);
            b.UseSetting("Claves:Firma", firma);
            b.UseSetting("ConnectionStrings:Legado", "Server=127.0.0.1;Port=1;Database=fa_legado;Connection Timeout=2");
            b.UseSetting("ConnectionStrings:Nuevo", "Server=127.0.0.1;Port=1;Database=andina_nuevo;Connection Timeout=2");
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton<IRepositorioUsuarios, Legado>();
                s.AddSingleton<IRepositorioClaves>(_claves);
            });
        });

    public void Dispose()
    {
        _api.Dispose();
        _fabrica.Dispose();
    }

    async Task<HttpStatusCode> Entrar(string clave) =>
        (await _api.PostAsJsonAsync("/api/sesion", new { usuario = "admin", clave })).StatusCode;

    [Fact]
    public async Task CA28_FilaInsertadaConLoQueHayEnLaBase_NoDejaEntrar()
    {
        // Todo lo que puede calcular quien lee 0_users y escribe en clave_usuario.
        var falsa = new ClaveGuardada(Pbkdf2(DelAtacante), Pbkdf2(Md5Real));
        _claves.Filas["admin"] = falsa;

        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar(DelAtacante));
        Assert.Equal(HttpStatusCode.OK, await Entrar(Real));
        Assert.NotSame(falsa, _claves.Filas["admin"]);
    }

    [Fact]
    public async Task CA28_CambiarSoloElHashDeUnaFilaValida_NoDejaEntrar()
    {
        Assert.Equal(HttpStatusCode.OK, await Entrar(Real));
        var valida = _claves.Filas["admin"];
        _claves.Filas["admin"] = new ClaveGuardada(Pbkdf2(DelAtacante), valida.HuellaLegado);

        Assert.Equal(HttpStatusCode.Unauthorized, await Entrar(DelAtacante));
        // Y tampoco deja fuera al dueño.
        Assert.Equal(HttpStatusCode.OK, await Entrar(Real));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("corta")]
    public void CA28_SinUnaFirmaDe32Caracteres_ElApiNoArranca(string firma)
    {
        using var fabrica = Fabrica(firma);

        var error = Record.Exception(() => fabrica.CreateClient());

        Assert.True(error is not null, "El API arrancó sin una firma válida");
        Assert.Contains("Claves:Firma", error.ToString());
    }
}