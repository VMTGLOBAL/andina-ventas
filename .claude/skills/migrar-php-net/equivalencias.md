# Equivalencias PHP (FrontAccounting) → C# (.NET 10)

| En el legado | En el sistema nuevo |
|---|---|
| `db_query("SELECT ... FROM ".TB_PREF."debtors_master")` | Repositorio EF Core detrás de un puerto del Dominio |
| SQL armado con concatenación y `db_escape()` | LINQ o consultas parametrizadas; nunca concatenar |
| `$_POST['qty']`, `$_GET['OrderNumber']` | DTO de entrada en el endpoint, validado antes de llegar al Dominio |
| `$_SESSION['Items']` (objeto `Cart` en sesión) | Entidad del Dominio (`Pedido`, `Factura`) construida y validada en un servicio |
| `display_error(...); return false;` | `Resultado<T>.Falla("mensaje")` |
| `check_num('qty', 0)` | Validación en el DTO y regla en el Dominio |
| `input_num()` / `user_numeric()` | `decimal.Parse` con `CultureInfo` explícita |
| `round2($valor, user_price_dec())` | `Math.Round(valor, 2, MidpointRounding.AwayFromZero)` en el punto que indique la spec |
| números `float` | `decimal` |
| `begin_transaction()` / `commit_transaction()` | Una unidad de trabajo: `SaveChangesAsync` en una transacción |
| `$Refs->get_next(ST_SALESINVOICE)` | Servicio de numeración (`001-001-000000001`) en el Dominio con su puerto |
| `get_tax_group_items_as_array()` + `tax_calc.inc` | Servicio `CalculadoraIva` puro y probado con los casos dorados |
| Texto guardado con `htmlspecialchars` (`&amp;`) | Texto plano en la base; se codifica solo al mostrar |
| Claves con `md5()` | Fuera de alcance hoy: el sistema nuevo no migra usuarios |
| `hidden('OrderNumber')` + recarga de página | Estado del componente Blazor |
| `print_document_link()` → `reporting/prn_redirect.php` → `repNNN.php` con `pdf_report.inc` (TCPDF) | Página Blazor `/{documento}/{numero}/imprimir` con CSS `@media print`; el navegador hace el PDF. Se migran los datos que imprime el `repNNN.php`, no el código de TCPDF |
| Constantes de tipo (`ST_SALESQUOTE = 32`, `ST_SALESORDER = 30`, `ST_CUSTDELIVERY = 13`, `ST_SALESINVOICE = 10`) | `enum TipoDocumento` |