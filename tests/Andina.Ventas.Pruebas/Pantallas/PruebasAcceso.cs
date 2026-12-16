using System.Net;
using System.Reflection;
using Andina.Ventas.Web.Components;
using Andina.Ventas.Web.Servicios;
using Microsoft.AspNetCore.Components;

namespace Andina.Ventas.Pruebas.Pantallas;

/// specs/acceso.md, parte Web: se prueba contra el front entero.
public class PruebasAcceso : IDisposable
{
    readonly FrontEnMemoria _front = new();

    public void Dispose() => _front.Dispose();

    /// Todas las rutas del front salvo las que no son pantallas del sistema, con un número cualquiera.
    static List<string> RutasDePantallas() => typeof(App).Assembly.GetTypes()
        .SelectMany(t => t.GetCustomAttributes<RouteAttribute>())
        .Select(r => r.Template.Replace("{Numero}", "X-1"))
        .Except(["/entrar", "/not-found", "/Error"])
        .Order()
        .ToList();

    public static TheoryData<string> Rutas()
    {
        var datos = new TheoryData<string>();
        foreach (var ruta in RutasDePantallas()) datos.Add(ruta);
        return datos;
    }

    [Theory]
    [MemberData(nameof(Rutas))]
    public async Task CA10_SinSesionCualquierPantallaRedirigeAEntrar(string ruta)
    {
        var respuesta = await _front.Navegador.GetAsync(ruta);

        Assert.Equal($"/entrar?volver={Uri.EscapeDataString(ruta)}", FrontEnMemoria.Destino(respuesta));
        Assert.Empty(_front.Api.Llamadas);
    }

    [Fact]
    public void CA10_SeRevisanTambienLasPaginasDeImpresion()
    {
        var rutas = RutasDePantallas();

        Assert.Contains("/pedidos/X-1/imprimir", rutas);
        Assert.Contains("/facturas/X-1/imprimir", rutas);
        Assert.Equal(10, rutas.Count);
    }

    [Fact]
    public async Task CA10_AlEntrarVuelveALaPantallaPedida()
    {
        _front.Api.Sesion = RespuestaApi<SesionApi>.Ok(FrontEnMemoria.Vendedor);
        var entrar = FrontEnMemoria.Destino(await _front.Navegador.GetAsync("/pedidos/PED-00004/imprimir"));

        var respuesta = await _front.EntrarAsync(entrar);

        Assert.Equal("/pedidos/PED-00004/imprimir", FrontEnMemoria.Destino(respuesta));
    }

    [Theory]
    [InlineData("https://otro.example/robar")]
    [InlineData("//otro.example/robar")]
    [InlineData("/\\otro.example")]
    public async Task CA10_SoloVuelveADireccionesDeLaPropiaAplicacion(string volver)
    {
        _front.Api.Sesion = RespuestaApi<SesionApi>.Ok(FrontEnMemoria.Vendedor);

        var respuesta = await _front.EntrarAsync($"/entrar?volver={Uri.EscapeDataString(volver)}");

        Assert.Equal("/", FrontEnMemoria.Destino(respuesta));
    }

    [Fact]
    public async Task CA11_ConLaClaveCorrectaAbreInicioConElNombreDelUsuario()
    {
        _front.Api.Sesion = RespuestaApi<SesionApi>.Ok(FrontEnMemoria.Vendedor);

        var respuesta = await _front.EntrarAsync();

        Assert.Equal("/", FrontEnMemoria.Destino(respuesta));
        Assert.Contains(respuesta.Headers.GetValues("Set-Cookie"), c => c.StartsWith("Andina.Sesion=") && c.Contains("httponly"));
        Assert.Equal(1, _front.Api.Veces("POST /api/sesion"));
        var inicio = await _front.Navegador.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, inicio.StatusCode);
        var documento = await FrontEnMemoria.DocumentoAsync(inicio);
        Assert.Equal("Ana Vendedora", documento.QuerySelector("[data-prueba='usuario-actual']")!.TextContent.Trim());
        Assert.NotNull(documento.QuerySelector("[data-prueba='salir']"));
        Assert.Equal(5, documento.QuerySelectorAll("[data-prueba^='menu-']").Length);
    }

    [Fact]
    public async Task CA12_Con401SeQuedaEnEntrarConElMensajeYSinRepintarLaClave()
    {
        _front.Api.Sesion = RespuestaApi<SesionApi>.Falla(401, "Usuario o clave incorrectos");

        var respuesta = await _front.EntrarAsync(clave: "clave-mala-123");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var html = await respuesta.Content.ReadAsStringAsync();
        var documento = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(html);
        Assert.Equal("Usuario o clave incorrectos", documento.QuerySelector("[data-prueba='error']")!.TextContent.Trim());
        Assert.Equal("alumno", documento.QuerySelector("[data-prueba='usuario']")!.GetAttribute("value"));
        Assert.False(documento.QuerySelector("[data-prueba='clave']")!.HasAttribute("value"));
        Assert.DoesNotContain("clave-mala-123", html);
        Assert.False(respuesta.Headers.TryGetValues("Set-Cookie", out var cookies)
            && cookies.Any(c => c.StartsWith("Andina.Sesion=")));
        Assert.Equal(HttpStatusCode.Redirect, (await _front.Navegador.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task CA13_SinFacturasEnElMenuLaDireccionMuestraQueNoTienePermiso()
    {
        await _front.EntrarComoAsync(FrontEnMemoria.Vendedor with { Menu = ["inicio", "pedidos"], Acciones = [] });

        foreach (var ruta in new[] { "/facturas", "/facturas/001-001-000000005", "/facturas/001-001-000000005/imprimir", "/clientes" })
        {
            var respuesta = await _front.Navegador.GetAsync(ruta);
            var documento = await FrontEnMemoria.DocumentoAsync(respuesta);

            Assert.Contains("No tienes permiso para esta opción", documento.Body!.TextContent);
            Assert.Null(documento.QuerySelector("[data-prueba='menu-facturas']"));
            Assert.Null(documento.QuerySelector("[data-prueba='documento']"));
            // Sin permiso la pantalla ni se crea: no queda nada que el circuito pueda activar.
            Assert.DoesNotContain("<!--Blazor:", await respuesta.Content.ReadAsStringAsync());
        }

        Assert.Equal(["POST /api/sesion"], _front.Api.Llamadas);
        var permitida = await _front.Navegador.GetAsync("/pedidos");
        Assert.Contains("<!--Blazor:", await permitida.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CA15_SalirBorraLaCookieYLaDireccionAnteriorYaNoAbre()
    {
        await _front.EntrarComoAsync(FrontEnMemoria.Vendedor);
        Assert.Equal(HttpStatusCode.OK, (await _front.Navegador.GetAsync("/clientes")).StatusCode);

        var respuesta = await _front.SalirAsync("/clientes");

        Assert.Equal("/entrar", FrontEnMemoria.Destino(respuesta));
        Assert.Contains(respuesta.Headers.GetValues("Set-Cookie"), c => c.StartsWith("Andina.Sesion=;"));
        Assert.Equal("/entrar?volver=%2Fclientes",
            FrontEnMemoria.Destino(await _front.Navegador.GetAsync("/clientes")));
    }

    [Fact]
    public async Task CA15_SalirExigeElTokenAntifalsificacion()
    {
        await _front.EntrarComoAsync(FrontEnMemoria.Vendedor);

        var respuesta = await _front.Navegador.PostAsync("/salir", new FormUrlEncodedContent([]));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _front.Navegador.GetAsync("/clientes")).StatusCode);
    }

    [Fact]
    public async Task CA16_DiezMinutosSinActividadMandanAEntrar()
    {
        await _front.EntrarComoAsync(FrontEnMemoria.Vendedor);

        _front.Pasan(11);

        Assert.Equal("/entrar?volver=%2Fpedidos", FrontEnMemoria.Destino(await _front.Navegador.GetAsync("/pedidos")));
    }

    [Fact]
    public async Task CA16_CadaPantallaReiniciaLosDiezMinutos()
    {
        await _front.EntrarComoAsync(FrontEnMemoria.Vendedor);

        // Más de diez minutos en total, pero nunca diez seguidos sin abrir nada; la primera, antes de la mitad.
        foreach (var minutos in new[] { 3, 9, 9 })
        {
            _front.Pasan(minutos);
            Assert.Equal(HttpStatusCode.OK, (await _front.Navegador.GetAsync("/clientes")).StatusCode);
        }
    }

    [Fact]
    public async Task CA16_UsarUnaPantallaAbiertaTambienCuentaComoActividad()
    {
        await _front.EntrarComoAsync(FrontEnMemoria.Vendedor);

        _front.Pasan(9);
        Assert.Equal(HttpStatusCode.NoContent, (await _front.Navegador.GetAsync("/sesion/actividad")).StatusCode);
        _front.Pasan(9);

        Assert.Equal(HttpStatusCode.OK, (await _front.Navegador.GetAsync("/clientes")).StatusCode);
    }

    [Fact]
    public async Task CA16_LosArchivosEstaticosNoCuentanComoActividad()
    {
        await _front.EntrarComoAsync(FrontEnMemoria.Vendedor);

        _front.Pasan(9);
        await _front.Navegador.GetAsync("/app.css");
        _front.Pasan(2);

        Assert.Equal(HttpStatusCode.Redirect, (await _front.Navegador.GetAsync("/clientes")).StatusCode);
    }

    [Fact]
    public async Task CA17_ElFormularioTieneLabelsClaveOcultaYTokenAntifalsificacion()
    {
        var documento = await FrontEnMemoria.DocumentoAsync(await _front.Navegador.GetAsync("/entrar"));

        Formularios.Revisar(documento.ChildNodes);
        Assert.Equal(["Usuario", "Contraseña"], documento.QuerySelectorAll("label").Select(l => l.TextContent.Trim()));
        Assert.Equal("password", documento.QuerySelector("[data-prueba='clave']")!.GetAttribute("type"));
        var formulario = documento.QuerySelector("[data-prueba='entrar']")!.Closest("form")!;
        Assert.Equal("post", formulario.GetAttribute("method"));
        Assert.NotNull(formulario.QuerySelector("input[name='__RequestVerificationToken']"));
        // Estática y sin menú: ni marca «lista» ni barra.
        Assert.Null(documento.QuerySelector("[data-prueba='lista'], [data-prueba^='menu-'], [data-prueba='salir']"));
    }
}
