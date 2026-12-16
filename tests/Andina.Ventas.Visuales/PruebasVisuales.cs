using Microsoft.Playwright;

namespace Andina.Ventas.Visuales;

[Collection("visuales")]
public sealed class PruebasVisuales(Entorno entorno)
{
    [Theory]
    [InlineData("vacio", 1280)]
    [InlineData("vacio", 375)]
    [InlineData("escrito", 1280)]
    [InlineData("escrito", 375)]
    [InlineData("foco", 1280)]
    [InlineData("foco", 375)]
    [InlineData("error", 1280)]
    [InlineData("error", 375)]
    public async Task Entrar(string estado, int ancho)
    {
        await using var contexto = await NuevoContextoAsync(ancho);
        var pagina = await contexto.NewPageAsync();
        await pagina.GotoAsync(entorno.WebUrl + "/entrar");

        switch (estado)
        {
            case "escrito":
                await pagina.FillAsync("[data-prueba=usuario]", "vendedor1");
                await pagina.FillAsync("[data-prueba=clave]", "12345678");
                await pagina.EvaluateAsync("() => document.activeElement?.blur()");
                break;
            case "foco":
                await pagina.FocusAsync("[data-prueba=usuario]");
                break;
            case "error":
                await EnviarAsync(pagina, "clave-equivocada", "[data-prueba=error][role=alert]");
                break;
        }

        await SinScrollHorizontalAsync(pagina);
        await Comparador.VerificarAsync(pagina, $"entrar-{estado}-{ancho}");
    }

    [Theory]
    [InlineData(ModoPedidos.ConDatos, "con-datos", 1280)]
    [InlineData(ModoPedidos.ConDatos, "con-datos", 375)]
    [InlineData(ModoPedidos.Vacio, "vacio", 1280)]
    [InlineData(ModoPedidos.Vacio, "vacio", 375)]
    [InlineData(ModoPedidos.Error, "error", 1280)]
    [InlineData(ModoPedidos.Error, "error", 375)]
    public async Task Pedidos(ModoPedidos modo, string estado, int ancho)
    {
        entorno.Api.Modo = modo;
        await using var contexto = await NuevoContextoAsync(ancho);
        var pagina = await contexto.NewPageAsync();

        await pagina.GotoAsync(entorno.WebUrl + "/entrar");
        await EnviarAsync(pagina, ApiFalso.ClaveCorrecta, "[data-prueba=salir]");
        await pagina.GotoAsync(entorno.WebUrl + "/pedidos");
        // «lista» aparece cuando el circuito de Blazor atiende y la pantalla terminó de cargar (CA-P13).
        await pagina.WaitForSelectorAsync("[data-prueba=lista]", new() { State = WaitForSelectorState.Attached });
        await pagina.EvaluateAsync("() => document.activeElement?.blur()");

        await SinScrollHorizontalAsync(pagina);
        await Comparador.VerificarAsync(pagina, $"pedidos-{estado}-{ancho}");
    }

    Task<IBrowserContext> NuevoContextoAsync(int ancho) => entorno.Navegador.NewContextAsync(new()
    {
        ViewportSize = new() { Width = ancho, Height = 800 },
        DeviceScaleFactor = 1,
        Locale = "es-EC",
        TimezoneId = "America/Guayaquil",
        ColorScheme = ColorScheme.Light,
        ReducedMotion = ReducedMotion.Reduce,
    });

    /// Envía el formulario de /entrar y espera a que aparezca lo que solo está en la página de respuesta.
    static async Task EnviarAsync(IPage pagina, string clave, string esperado)
    {
        await pagina.FillAsync("[data-prueba=usuario]", "vendedor1");
        await pagina.FillAsync("[data-prueba=clave]", clave);
        await pagina.ClickAsync("[data-prueba=entrar]");
        await pagina.WaitForSelectorAsync(esperado);
        await pagina.EvaluateAsync("() => document.activeElement?.blur()");
    }

    // La página no se desplaza de lado; una tabla sí puede hacerlo dentro de su contenedor.
    static async Task SinScrollHorizontalAsync(IPage pagina)
    {
        var sobra = await pagina.EvaluateAsync<int>(
            "() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(sobra <= 0, $"La página se desplaza {sobra}px en horizontal.");
    }
}
