# Spec · Base común

Estado: Aprobada
Fuente: notas del recorte del legado, datos de Comercial Andina en `fa_legado` y `docs/contrato-api.md`

## Qué hace hoy el legado
Clientes, productos, listas de precios, IVA y numeración viven en tablas maestras (`0_debtors_master`, `0_cust_branch`, `0_stock_master`, `0_prices`, `0_sales_types`, `0_tax_types`, `0_tax_groups`, `0_reflines`) y se leen desde cada página de ventas. Las reglas de precio e impuesto están en `app/sales/includes/cart_class.inc` y `app/taxes/tax_calc.inc` del legado.

## Alcance
- Entra: solución .NET de 4 proyectos, entidades Cliente, Producto y ListaPrecios, calculadora de IVA, numeración de documentos, `Resultado<T>`, lectura directa de las tablas maestras de `fa_legado` con el usuario `andina_app` (sin copiar datos), esquema propio `andina_nuevo` con su migración inicial, `GET /api/salud`.
- Queda fuera: usuarios y claves, cobros, reportes PDF. Del proyecto Web solo se crea el esqueleto Blazor en http://localhost:5290 con `Api:Url` en `appsettings.json`; las pantallas son del frente `pantallas`, con su design system en `src/Andina.Ventas.Web/CLAUDE.md`.

## Criterios de aceptación
| Código | Dado | Cuando | Entonces |
|---|---|---|---|
| CA-01 | La solución recién clonada | `dotnet build Andina.Ventas.slnx` | Compila sin errores ni advertencias nuevas |
| CA-02 | Un producto con tarifa 15 % y precio sin IVA 10,00 | Se calcula el IVA de 3 unidades | IVA 4,50 y total 34,50 |
| CA-03 | Un producto con tarifa 0 % | Se calcula el IVA | IVA 0,00 |
| CA-04 | Un cliente exento | Se calcula el IVA de cualquier producto | IVA 0,00 y el precio se toma sin IVA |
| CA-05 | Lista Minorista (precios con IVA incluido) | Se pide el precio sin IVA de un producto de 11,50 | 10,00 |
| CA-06 | Lista Mayorista (factor 0,9 sobre el precio sin IVA) | Se pide el precio de un producto de 10,00 sin IVA | 9,00 sin IVA |
| CA-07 | La última factura es `001-001-000000004` | Se pide el siguiente número de factura | `001-001-000000005` |
| CA-08 | Un cliente bloqueado por mora | Se intenta crear un documento para él | `Resultado` en falla con el mensaje «El cliente está bloqueado» |
| CA-09 | La base compartida preparada con `db/base-compartida.sql` | Se pide `GET /api/clientes` y `GET /api/productos` | Devuelven los 8 clientes y 10 productos leídos de `fa_legado`, sin copiarlos a `andina_nuevo` |
| CA-10 | Un nombre de cliente guardado como `Ferretería &amp; Pinturas` en el legado | Se lee | Se devuelve como `Ferretería & Pinturas` |
| CA-11 | `Legado:Prefijo` vale `0_` | Se arma el modelo de `LegadoContext` | Las entidades apuntan a `0_debtors_master`, `0_stock_master`, `0_prices`; con otro prefijo, a las tablas con ese prefijo |
| CA-12 | Una entidad del legado modificada en `LegadoContext` | Se llama a `SaveChanges` | Falla con «El legado es de solo lectura» y no se envía nada a la base |
| CA-13 | La API arrancada | Se pide `GET /api/salud` | Responde 200 con `{ "legado": "ok", "nuevo": "ok" }`, o 503 diciendo cuál base no responde |

## Casos dorados
Ninguno propio: los usan los frentes de pedidos y facturas.

## Decisiones
| Comportamiento del legado | Evidencia | Decisión | Por qué |
|---|---|---|---|
| El factor de la lista Mayorista se aplica sobre el precio con IVA y luego se vuelve a sumar IVA (doble IVA) | Inventario del explorador | Corregir (CA-06) | Cobra de más al cliente mayorista |
| El cliente exento paga el precio con IVA incluido | Inventario del explorador | Corregir (CA-04) | Contradice su condición de exento |
| Una factura descuadra 1 centavo por redondear cada línea antes de sumar | Inventario del explorador | Replicar el punto de redondeo de CLAUDE.md y documentar la diferencia | Los totales deben cuadrar con las facturas ya emitidas |
| Textos guardados con entidades HTML | Inventario del explorador | Corregir al importar (CA-10) | El texto plano se codifica solo al mostrar |
| El sistema nuevo y el legado comparten la base | `db/base-compartida.sql` | Leer maestros de `fa_legado` y escribir solo en `andina_nuevo` | No hay que migrar datos todavía y el legado sigue siendo el dueño de sus tablas |
| La numeración de facturas sigue la del legado | `0_debtor_trans` y `0_reflines` | El siguiente número sale del mayor entre el último del legado y el último de `andina_nuevo` | Mientras convivan, ningún número se repite |
| Claves en MD5 sin sal | `0_users.password` | Fuera de alcance | El sistema nuevo no migra usuarios hoy |

## Contrato
Completo en `docs/contrato-api.md`. Este frente implementa:
- `GET /api/clientes` y `GET /api/clientes/{codigo}`
- `GET /api/productos` y `GET /api/productos/{codigo}`
- `GET /api/precios?producto={codigo}&lista={minorista|mayorista}` → precio sin IVA, IVA y precio final
- `GET /api/salud`

## Datos
- `appsettings.json` trae las cadenas de XAMPP (`ConnectionStrings:Legado` y `ConnectionStrings:Nuevo`, puerto 3306). Con Docker se cambian con variables de entorno, como dice `CLAUDE.md`: cambia solo el puerto, 3307; las bases se llaman igual.
- `LegadoContext` mapea solo las columnas que usa el sistema nuevo. Las pruebas de `tests/Andina.Ventas.Pruebas` no se conectan a la base.