using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using MySqlConnector;
using UglyToad.PdfPig;

namespace Andina.Ventas.Paridad;

/// Hace en el legado lo mismo que haría una persona: entra y emite una factura directa.
/// Los resultados se leen de la base con el usuario de solo lectura andina_app.
public sealed class LegadoUi(IPage pagina, Configuracion cfg, Selectores sel)
{
    public async Task EntrarAsync()
    {
        var s = sel.Login;
        await pagina.GotoAsync(cfg.LegadoUrl + s.Ruta);
        await pagina.FillAsync(s.Usuario, cfg.Usuario);
        await pagina.FillAsync(s.Clave, cfg.Clave);
        if (await pagina.Locator(s.Empresa).CountAsync() > 0)
            await pagina.SelectOptionAsync(s.Empresa, "0");
        await pagina.ClickAsync(s.Entrar);
        await pagina.WaitForSelectorAsync(s.Listo, new() { Timeout = 15000 });
    }

    public async Task<Resultado> FacturaDirectaAsync(Escenario e)
    {
        var s = sel.FacturaDirecta;
        await pagina.GotoAsync(cfg.LegadoUrl + s.Ruta);
        await ElegirAsync(s.Cliente, e.Cliente);
        foreach (var l in e.Lineas)
        {
            await ElegirAsync(s.Producto, l.Producto);
            await pagina.FillAsync(s.Cantidad, l.Cantidad.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await pagina.ClickAsync(s.Agregar);
            await EsperarRespuestaAsync();
        }

        // El tiempo del legado se mide desde «Place Invoice» hasta la página de confirmación.
        var reloj = Stopwatch.StartNew();
        await pagina.ClickAsync(s.Facturar);
        var patron = new Regex(s.Confirmacion);
        await pagina.WaitForURLAsync(patron, new() { Timeout = 30000 });
        reloj.Stop();

        var numero = long.Parse(patron.Match(pagina.Url).Groups[1].Value);
        return await LeerFacturaAsync(numero, reloj.ElapsedMilliseconds);
    }

    async Task ElegirAsync(string selector, string valor)
    {
        // El legado recarga la pantalla por AJAX cada vez que cambia una lista.
        await pagina.SelectOptionAsync(selector, valor);
        await EsperarRespuestaAsync();
    }

    // El legado muestra #ajaxmark al enviar y lo oculta cuando ya repintó la pantalla. NetworkIdle no sirve:
    // en una página ya cargada vuelve enseguida, y la respuesta tardía reponía la cantidad en 1.
    Task EsperarRespuestaAsync() =>
        pagina.Locator("#ajaxmark").WaitForAsync(new() { State = WaitForSelectorState.Hidden, Timeout = 15000 });

    async Task<Resultado> LeerFacturaAsync(long transNo, long ms)
    {
        var p = cfg.Prefijo;
        await using var cn = new MySqlConnection(cfg.Conexion);
        await cn.OpenAsync();

        string referencia, nombre; long pedido; decimal total;
        await using (var c = new MySqlCommand(
            $"SELECT t.reference, t.order_, t.ov_amount + t.ov_gst + t.ov_freight + t.ov_freight_tax + t.ov_discount, d.name " +
            $"FROM `{p}debtor_trans` t JOIN `{p}debtors_master` d ON d.debtor_no = t.debtor_no " +
            $"WHERE t.type = 10 AND t.trans_no = @n", cn))
        {
            c.Parameters.AddWithValue("@n", transNo);
            await using var r = await c.ExecuteReaderAsync();
            if (!await r.ReadAsync()) throw new InvalidOperationException($"No encuentro la factura {transNo} del legado.");
            referencia = r.GetString(0); pedido = r.GetInt64(1); total = Math.Round(r.GetDecimal(2), 2); nombre = r.GetString(3);
        }

        decimal iva;
        await using (var c = new MySqlCommand(
            $"SELECT COALESCE(SUM(amount), 0) FROM `{p}trans_tax_details` WHERE trans_type = 10 AND trans_no = @n", cn))
        {
            c.Parameters.AddWithValue("@n", transNo);
            iva = Math.Round(Convert.ToDecimal(await c.ExecuteScalarAsync()), 2);
        }

        string estado;
        await using (var c = new MySqlCommand(
            $"SELECT COALESCE(SUM(quantity), 0), COALESCE(SUM(qty_sent), 0) FROM `{p}sales_order_details` " +
            $"WHERE trans_type = 30 AND order_no = @o", cn))
        {
            c.Parameters.AddWithValue("@o", pedido);
            await using var r = await c.ExecuteReaderAsync();
            await r.ReadAsync();
            var pedidoCompleto = r.GetDecimal(1) >= r.GetDecimal(0) && r.GetDecimal(0) > 0;
            // Hay factura (la que acabamos de leer): si todo se despachó, el pedido quedó facturado.
            estado = pedidoCompleto ? "Facturado" : "Pendiente";
        }

        return new Resultado(total - iva, iva, total, referencia, estado, ms)
        {
            NumeroPedido = pedido.ToString(), TransNo = transNo, NombreCliente = nombre,
        };
    }

    /// Imprime como los enlaces «Print This Order» y «Print Sales Invoice»: reporting/prn_redirect.php
    /// devuelve el PDF que arma el legado (rep109 para el pedido, rep107 para la factura).
    /// Guarda el PDF en paridad-resultados/impresion/ y revisa que lleve cliente, productos, total y, en la factura, su número.
    public async Task<Impreso> ImprimirAsync(string tipo, Resultado r, Escenario e, string carpeta)
    {
        var ruta = tipo == "factura"
            ? $"reporting/prn_redirect.php?PARAM_0={r.TransNo}-10&PARAM_1={r.TransNo}-10&PARAM_2=&PARAM_3=0&PARAM_4=&PARAM_5=&PARAM_6=&PARAM_7=0&REP_ID=107"
            : $"reporting/prn_redirect.php?PARAM_0={r.NumeroPedido}&PARAM_1={r.NumeroPedido}&PARAM_2=&PARAM_3=0&PARAM_4=0&PARAM_5=&PARAM_6=0&REP_ID=109";
        // Usa la sesión de la página que ya entró al legado.
        var respuesta = await pagina.Context.APIRequest.GetAsync(cfg.LegadoUrl + ruta);
        var tipoContenido = respuesta.Headers.TryGetValue("content-type", out var t) ? t : "";
        if (!tipoContenido.Contains("pdf"))
            return new Impreso("-", $"el PDF (el legado respondió {respuesta.Status} {tipoContenido})");

        var bytes = await respuesta.BodyAsync();
        Directory.CreateDirectory(carpeta);
        var archivo = Path.Combine(carpeta, $"legado-{tipo}-{e.Id}.pdf");
        await File.WriteAllBytesAsync(archivo, bytes);

        using var pdf = PdfDocument.Open(bytes);
        var texto = string.Join(" ", pdf.GetPages().Select(p => p.Text));
        var datos = new List<(string, string?)> { ("cliente", r.NombreCliente), ("total", Revision.Monto(r.Total)) };
        if (tipo == "factura") datos.Add(("número", r.NumeroFactura));
        datos.AddRange(e.Lineas.Select(l => ($"producto {l.Producto}", (string?)l.Producto)));
        return new Impreso(archivo, Revision.Faltantes(texto, datos));
    }
}
