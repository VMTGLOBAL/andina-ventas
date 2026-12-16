using System.Text.Json;
using Microsoft.Playwright;

namespace Andina.Ventas.Visuales;

/// Compara la página con su imagen de referencia, píxel a píxel. La comparación corre en el mismo navegador,
/// así que no hace falta una librería de imágenes.
public static class Comparador
{
    // Margen para diferencias de suavizado. Un cambio de color en un botón son miles de píxeles.
    const int MaximoDePixelesDistintos = 150;

    public static async Task VerificarAsync(IPage pagina, string nombre)
    {
        await pagina.EvaluateAsync("() => document.fonts.ready");

        // Modo para mirar: con ventana real el suavizado de fuentes cambia, así que no se compara ni se regenera.
        if (Entorno.Visible)
        {
            await pagina.WaitForTimeoutAsync(2000);
            return;
        }

        await pagina.Mouse.MoveAsync(0, 0);
        var actual = await pagina.ScreenshotAsync(new()
        {
            FullPage = true,
            Animations = ScreenshotAnimations.Disabled,
            Caret = ScreenshotCaret.Hide,
        });

        var referencia = Path.Combine(Entorno.Proyecto, "referencias", nombre + ".png");
        if (Environment.GetEnvironmentVariable("VISUALES_ACTUALIZAR") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(referencia)!);
            await File.WriteAllBytesAsync(referencia, actual);
            return;
        }

        Assert.True(File.Exists(referencia),
            $"Falta la referencia {referencia}. Créala con: dotnet test tests/Andina.Ventas.Visuales -e VISUALES_ACTUALIZAR=1");

        var resultado = await pagina.EvaluateAsync<JsonElement>(Script, new[]
        {
            Convert.ToBase64String(await File.ReadAllBytesAsync(referencia)),
            Convert.ToBase64String(actual),
        });
        var distintos = resultado.GetProperty("distintos").GetInt32();
        if (distintos >= 0 && distintos <= MaximoDePixelesDistintos) return;

        var carpeta = Path.Combine(Entorno.Proyecto, "resultados");
        Directory.CreateDirectory(carpeta);
        var rutaActual = Path.Combine(carpeta, nombre + ".actual.png");
        await File.WriteAllBytesAsync(rutaActual, actual);

        if (distintos < 0)
            Assert.Fail($"{nombre}: cambió el tamaño, de {resultado.GetProperty("antes").GetString()} a "
                + $"{resultado.GetProperty("ahora").GetString()}.\n  Referencia: {referencia}\n  Actual:     {rutaActual}");

        var rutaDiferencia = Path.Combine(carpeta, nombre + ".diferencia.png");
        await File.WriteAllBytesAsync(rutaDiferencia, Convert.FromBase64String(resultado.GetProperty("imagen").GetString()!));
        Assert.Fail($"{nombre}: {distintos} píxeles distintos (se toleran {MaximoDePixelesDistintos}).\n"
            + $"  Referencia: {referencia}\n  Actual:     {rutaActual}\n  Diferencia: {rutaDiferencia}");
    }

    // Devuelve distintos = -1 si cambió el tamaño. En la imagen de diferencia, lo que cambió va en magenta.
    const string Script = """
        async ([a, b]) => {
            const leer = async datos => createImageBitmap(await (await fetch('data:image/png;base64,' + datos)).blob());
            const [x, y] = [await leer(a), await leer(b)];
            if (x.width !== y.width || x.height !== y.height)
                return { distintos: -1, antes: x.width + 'x' + x.height, ahora: y.width + 'x' + y.height };
            const lienzo = document.createElement('canvas');
            lienzo.width = x.width;
            lienzo.height = x.height;
            const ctx = lienzo.getContext('2d', { willReadFrequently: true });
            ctx.drawImage(x, 0, 0);
            const p = ctx.getImageData(0, 0, x.width, x.height).data;
            ctx.drawImage(y, 0, 0);
            const salida = ctx.getImageData(0, 0, x.width, x.height);
            const q = salida.data;
            let distintos = 0;
            for (let i = 0; i < q.length; i += 4) {
                if (Math.abs(p[i] - q[i]) > 24 || Math.abs(p[i + 1] - q[i + 1]) > 24 || Math.abs(p[i + 2] - q[i + 2]) > 24) {
                    distintos++;
                    q[i] = 255; q[i + 1] = 0; q[i + 2] = 255;
                } else {
                    q[i + 3] = 70;
                }
            }
            if (distintos === 0) return { distintos };
            ctx.putImageData(salida, 0, 0);
            return { distintos, imagen: lienzo.toDataURL('image/png').split(',')[1] };
        }
        """;
}
