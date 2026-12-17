# Spec · Pedidos (cotización y pedido de venta)

Estado: Aprobada
Fuente: inventario del explorador (`docs/inventario/pedidos.md`) y consultas de solo lectura a `fa_legado` del 2026-12-12
Revisión del 2026-12-12: se agrega la columna «Corte»; las reglas de dinero se mudan a `specs/base-comun.md`; el contrato deja de repetirse aquí y manda `docs/contrato-api.md` (errores de negocio 422); se agregan CA-33 y CA-34.
Revisión del 2026-12-14: se agregan CA-35 y CA-36; D-06 queda verificada y CA-21 pasa al corte 1; el detalle usa las líneas y campos del contrato vigente.
Segunda revisión del 2026-12-14: se agregan CA-37 (precio negativo) y CA-38 (fecha de entrega), con sus decisiones D-10 y D-11.
Revisión del 2026-12-16: se agregan CA-39 a CA-44 contra llamadas directas al API; CA-15 queda reemplazado, CA-25 se reduce a la sucursal y CA-37 pasa a mirar el precio de la lista. Cambian D-05 y D-10 y se agrega D-12.

## Qué hace hoy el legado
La cotización y el pedido se crean en la misma pantalla (`app/sales/sales_order_entry.php:20-50`) y se guardan en las mismas tablas, `sales_orders` y `sales_order_details`, con `trans_type` 32 o 30 (`app/sales/includes/db/sales_order_db.inc:14-84`). Antes de guardar valida cliente, sucursal, fechas, líneas y stock (`app/sales/sales_order_entry.php:365-474`). El total se calcula en el carrito y en el cálculo de impuestos (`app/sales/includes/cart_class.inc:450-574`, `app/taxes/tax_calc.inc:144-239`). Al pasar una cotización a pedido, suma lo pedido a `qty_sent` de la cotización (`app/sales/includes/db/sales_order_db.inc:71-72`).

## Alcance
- Entra: crear, consultar, listar, modificar y cancelar cotizaciones y pedidos (D-09), y convertir cotización en pedido.
- Se modifican y cancelan solo los documentos creados en el sistema nuevo; `fa_legado` no se escribe.
- Queda fuera: venta de contado, prepago, kits, flete, moneda extranjera, cobros, adjuntos, correo de reposición, auditoría y pantallas (van en `specs/pantallas.md`).

## Cortes
- **Corte 1** (flujo feliz, lo que necesitan la paridad y las pantallas): crear el pedido con sus precios, IVA, numeración y validaciones básicas, calcular sin guardar y consultar. 24 criterios: se reparten en dos pasadas del `migrador` (CA-01 a CA-12 y el resto).
- **Corte 2**: cotizaciones, stock, fechas, modificar, cancelar, convertir, listados con filtros y concurrencia.

## Reglas de dinero
Las de `specs/base-comun.md`, sección «Reglas de dinero». Este frente las usa con la calculadora de la base común; no las vuelve a implementar.

## Criterios de aceptación
Un error de negocio («se rechaza») responde 422 con `{ "error": "mensaje" }` y no guarda nada.

| Código | Dado | Cuando | Entonces | Corte |
|---|---|---|---|---|
| CA-01 | Un cliente y al menos una línea | Se crea un pedido | Se guarda en `andina_nuevo` y devuelve número, subtotal, IVA y total; no se escribe en `fa_legado` | 1 |
| CA-02 | Un cliente y al menos una línea | Se crea una cotización | Igual que CA-01, como cotización | 2 |
| CA-03 | Documentos `PED-00003` y `COT-00002` como últimos en los dos sistemas | Se crea un pedido o una cotización | Recibe `PED-00004` o `COT-00003` (el mayor de los dos sistemas + 1) | 1 |
| CA-04 | Cliente de lista Minorista | Se agrega `MON-24` | Precio 218.39, con IVA incluido | 1 |
| CA-05 | Cliente de lista Mayorista | Se agrega `LAP-14` | Precio 879.75, más IVA (D-01) | 1 |
| CA-06 | Cliente exento de lista Minorista | Se agrega `MON-24` | Precio 218.39 e IVA 0.00 (D-02) | 1 |
| CA-07 | Producto de tarifa 0 % (`LIB-CONT`) | Se calcula el IVA | Esa línea no genera IVA | 1 |
| CA-08 | Cliente con 5 % de descuento (`debtor_no` 2) | Se agregan líneas | Cada línea lleva el 5 % | 1 |
| CA-09 | Una línea con cantidad, precio y descuento | Se calcula su total | `cantidad × precio × (1 − descuento)`, a 2 decimales con `AwayFromZero` | 1 |
| CA-10 | Precios sin IVA (líneas de DOR-04) | Se calcula el IVA | 327.11 (sobre la suma), no 327.12 | 1 |
| CA-11 | Precios con IVA incluido (líneas de DOR-01) | Se calcula el IVA | 4.08 (D-03) | 1 |
| CA-12 | Cualquier documento | Se devuelven los montos | `subtotal = total − IVA` | 1 |
| CA-13 | Falta cliente, sucursal o fecha | Se guarda | Se rechaza con un mensaje | 1 |
| CA-14 | Ninguna línea | Se guarda | Se rechaza | 1 |
| CA-15 | *Reemplazado el 2026-12-16.* La cantidad está en CA-39 y CA-40; el descuento ya no llega en la petición (CA-42) | | | 1 |
| CA-16 | Cliente o producto inexistente | Se guarda | Se rechaza y no se crea nada | 1 |
| CA-17 | Stock insuficiente y `allow_negative_stock` = 0 | Se guarda un pedido o una cotización | Se rechaza | 2 |
| CA-18 | Fecha de entrega o validez anterior a la del documento | Se guarda | Se rechaza | 2 |
| CA-19 | Venta a crédito sin destinatario de entrega, o pedido sin dirección | Se guarda | Se rechaza; la cotización no exige dirección | 2 |
| CA-20 | Una cotización del sistema nuevo | Se convierte en pedido | El pedido copia las cantidades pendientes y la cotización suma lo pedido, incluida la cantidad editada (S7) | 2 |
| CA-21 | Cliente en espera (`dissallow_invoices`) | Se guarda o se calcula un pedido | Se rechaza con «El cliente está bloqueado» (D-06; CA-08 de la base común) | 1 |
| CA-22 | Precio menor que el costo estándar | Se guarda | Se guarda y devuelve un aviso | 2 |
| CA-23 | Cotizaciones vencidas, convertidas o documentos de valor 0 | Se lista | No aparecen, salvo que se pida ver todo | 2 |
| CA-24 | Cliente Mayorista | Se agrega `MON-24` | Precio 196.55: 218.39 × 0.9 a 2 decimales (D-04) | 1 |
| CA-25 | Sucursal indicada por el vendedor | Se guarda | Se usa esa sucursal; si no viene, la de por defecto. El precio y el descuento no se pueden indicar (D-05, CA-42) | 1 |
| CA-26 | Un pedido con cantidades entregadas | Se baja una cantidad por debajo de lo entregado | Se rechaza | 2 |
| CA-27 | Un pedido sin entregas | Se cancela | Se borra; la cotización de origen conserva su `qty_sent` (S8) | 2 |
| CA-28 | Un pedido con entregas | Se cancela | Se cierra: la cantidad queda igual a lo entregado | 2 |
| CA-29 | Una cotización guardada | Se cancela | Se borra | 2 |
| CA-30 | Una cotización | Se convierte en pedido | El comentario del pedido es «Sales Quotation # n» (S14) | 2 |
| CA-31 | Documentos con IVA aparte | Se lista | El valor mostrado no incluye impuestos (S11) | 2 |
| CA-32 | Dos usuarios abren el mismo pedido o cotización y uno ya guardó | El otro guarda con la `version` anterior | Se rechaza con 409 y no cambia ni la cabecera ni las líneas (S5) | 2 |
| CA-33 | Un cliente y líneas | Se llama a `POST /api/pedidos/calcular` | Devuelve cada línea con `precio` e `importe`, y subtotal, IVA y total iguales a los que daría `POST /api/pedidos`; no guarda nada ni consume número | 1 |
| CA-34 | Pedidos guardados en `andina_nuevo` | Se pide `GET /api/pedidos` y `GET /api/pedidos/{numero}` | La lista sale del más nuevo al más viejo con número, cliente, nombre, fecha, estado y total; el detalle agrega líneas, subtotal, IVA, `ivaIncluido`, `sumaLineas` y `version`; 404 si el número no existe | 1 |
| CA-35 | Un pedido guardado y después cambia en el legado el precio, la descripción o el nombre del cliente | Se consulta o se factura | Mantiene los montos, líneas (con unidad, precio y descuento), exención y nombre del cliente que guardó | 1 |
| CA-36 | Un pedido cuyo guardado falla | Se guarda el siguiente | Recibe el número que no llegó a usarse | 1 |
| CA-37 | Una línea cuyo precio de lista es menor que 0 | Se guarda o se calcula un pedido | En un artículo de inventario (`mb_flag` distinto de `D`) se rechaza con «El precio no puede ser menor que 0»; en un servicio se admite si `allow_negative_prices` = 1 (D-10) | 1 |
| CA-38 | Un pedido sin `fechaEntrega` en la petición | Se guarda y se consulta | La fecha de entrega es la del pedido más `default_delivery_required` días (1); si la petición la trae, se usa esa. `GET /api/pedidos/{numero}` la devuelve (D-11) | 1 |

### Reglas contra llamadas directas al API (aprobado el 2026-12-16)
Salen de probar el API directamente: aceptó un pedido con cantidad 0, dejó crear y facturar un pedido en 0 y dejó fijar desde fuera el precio y el descuento.

| Código | Dado | Cuando | Entonces | Corte |
|---|---|---|---|---|
| CA-39 | Una línea sin cantidad o con cantidad 0 o menor (`-3`, `0`, o `0.00004`, que a los 4 decimales que se guardan es 0), sola o junto a líneas válidas | Se llama a `POST /api/pedidos` o a `POST /api/pedidos/calcular` | 400 con `{ "error": "La cantidad debe ser mayor que 0 y no pasar de 1000" }`; no guarda nada ni consume número. La cantidad se valida antes que cliente y productos. Con `0.5` se acepta | 1 |
| CA-40 | Una línea con cantidad mayor que 1000 (`1000.01`, `1001`), sola o junto a líneas válidas | Se llama a `POST /api/pedidos` o a `POST /api/pedidos/calcular` | 400 con el mismo mensaje de CA-39; no guarda nada ni consume número. Se compara la cantidad recibida, antes de redondearla. Con `1000` se acepta | 1 |
| CA-41 | Un cliente y una línea con un producto que no existe (`NO-EXISTE`), sola o junto a líneas válidas | Se llama a `POST /api/pedidos` o a `POST /api/pedidos/calcular` | 422 con `{ "error": "El producto no existe" }`; no guarda nada ni consume número | 1 |
| CA-42 | Un cuerpo que trae `precio` o `descuento` en una línea, o `subtotal`, `iva` o `total`, con cualquier valor (`0`, `-5`, `1`, `999999`) | Se llama a `POST /api/pedidos` o a `POST /api/pedidos/calcular` | Esos campos se ignoran, sin error: precios, descuentos, importes, subtotal, IVA y total son los mismos que con el cuerpo sin ellos, con el precio de la lista del cliente y el descuento del cliente. Por ejemplo, cliente 3 con `LAP-14` 2, `"precio": 0` y `"descuento": 1` da precio 977.50, descuento 0 y total 1955.00 | 1 |
| CA-43 | Un pedido Pendiente o Entregado cuyo cliente, en el momento de facturar, está bloqueado en el legado (aunque no lo estuviera al crear el pedido) o ya no está activo | Se llama a `POST /api/pedidos/{numero}/factura` | 422 con `{ "error": "El cliente está bloqueado" }`, o `"El cliente no existe"` si ya no está activo; no se crea la factura ni la entrega automática, no se consume ningún número y el pedido conserva su estado. Para la entrega, CA-08 de `specs/entregas.md` | 1 |
| CA-44 | Un cliente y líneas cuyo total calculado es 0 o menor (por ejemplo, una cantidad tan pequeña que el importe redondea a 0.00) | Se llama a `POST /api/pedidos` o a `POST /api/pedidos/calcular` | 422 con `{ "error": "El total debe ser mayor que 0" }`; no guarda nada ni consume número. Para la factura, CA-13 de `specs/facturas.md` | 1 |

## Casos dorados
De `docs/casos-dorados.md`. Son facturas; este frente reproduce subtotal, IVA y total del pedido con las mismas líneas.

| Caso | `debtor_no` y líneas | Subtotal | IVA | Total |
|---|---|---|---|---|
| DOR-01 | 8: `LIB-CONT` 2, `PAP-A4` 3, `MOU-INAL` 1 | 63.24 | 4.08 | 67.32 |
| DOR-02 | 2: `TON-85A` 20, `PAP-A4` 60, `TEC-USB` 15 | 1278.46 | 191.77 | 1470.23 |
| DOR-03 | 4: `MON-24` 1, `SRV-INST` 2 | 275.89 | 0.00 | 275.89 |
| DOR-04 | 1: `LAP-14` 2, `MON-24` 2, `CAB-HDMI` 4 | 2180.76 | 327.11 | 2507.87 |

El pedido original de DOR-02 (`PED-00002`) tiene 100 unidades de `PAP-A4` y total 1684.80; la factura cubre 60.

## Decisiones
En esta etapa todas se replican menos S5, que se corrige, por indicación del 2026-12-12. Las graves se corrigen más adelante (ver «Correcciones pendientes»). Las filas D salen de los datos o de cruzar el inventario con este proyecto; las filas S son las sospechas del inventario.

| Comportamiento del legado | Evidencia | Decisión (replicar o corregir) | Por qué |
|---|---|---|---|
| D-01. Doble IVA en Mayorista: toma el precio con IVA, lo multiplica por 0.9 y suma otro 15 % | `0_prices` solo tiene Minorista; `LAP-14` 977.50 × 0.9 = 879.75 en `PED-00001` | Replicar | |
| D-02. Al cliente exento le cobra el precio con IVA incluido | `MON-24` a 218.39 en la factura `001-001-000000004` | Replicar | |
| D-03. Con IVA incluido guarda 4.08 (27.23 × 15 %), no 4.09 (31.32 × 15 / 115); neto + IVA da 67.31 y el total es 67.32 | `0_trans_tax_details` de la factura `001-001-000000003` | Replicar | La fórmula se deduce de los datos; CA-11 la comprueba |
| D-04. El precio derivado se usa a 2 decimales | Precios guardados en `0_sales_order_details` | Replicar | |
| D-05. El vendedor elige sucursal y puede cambiar precio y descuento | `app/sales/sales_order_entry.php:371-389`, `:607-608` | Replicar la sucursal; corregir precio y descuento (2026-12-16) | Por el API se podía vender a 0.01 o con 100 % de descuento. CA-25 y CA-42 |
| D-06. Cliente en espera: muestra un error y no deja colocar el pedido | `app/sales/includes/ui/sales_order_ui.inc:356-357`, `app/sales/sales_order_entry.php:754-786` | Replicar | CA-21. Verificado en el código el 2026-12-14 |
| D-07. Convertir una cotización actualiza su `qty_sent` | `app/sales/includes/db/sales_order_db.inc:71-72` | Replicar solo en cotizaciones del sistema nuevo | No se puede escribir en `fa_legado`; las cotizaciones del legado se convierten en el legado |
| D-08. La numeración sigue el formato `PED-{00001}` y `COT-{00001}` | `0_reflines` | Replicar | El legado no ve los números del sistema nuevo y puede repetirlos |
| D-09. Permite modificar y cancelar (cierra si hubo entregas, borra si no) | `app/sales/sales_order_entry.php:617-655` | Replicar | Solo documentos del sistema nuevo |
| D-10. Rechaza el precio menor que 0 en artículos de inventario; en los demás solo si `allow_negative_prices` = 0 | `app/sales/sales_order_entry.php:543` | Replicar | CA-37. `allow_negative_prices` = 1 en los datos. Desde el 2026-12-16 el precio solo puede venir de la lista |
| D-11. La fecha de entrega propuesta es la del documento más `default_delivery_required` | `app/sales/includes/ui/sales_order_ui.inc:124`, `:433` | Replicar | CA-38. Que no sea anterior al documento es CA-18, del corte 2 |
| D-12. Regla del sistema nuevo: ningún pedido ni factura con total 0 o menor, y cantidades mayores que 0 y hasta 1000 | Prueba del API del 2026-12-16: `PED-00039` con cantidad 0 y `PED-00042` en 0 | Se aplica, sea cual sea el comportamiento del legado | Decisión del 2026-12-16. CA-39, CA-40, CA-44 y CA-13 de `specs/facturas.md` |
| S1. En CHF redondea a 0.05 el impuesto que ocupa una posición fija | `app/sales/includes/cart_class.inc:524-528` | Replicar | Sin efecto: moneda extranjera fuera de alcance |
| S2. El inventario dice que redondea el IVA por línea; los datos muestran redondeo sobre la suma (`PED-00001` = 2507.87, no 2507.88) | `app/taxes/tax_calc.inc:187-190`, `:231-236` | Replicar lo que muestran los datos | Confirmado: `tax_algorithm` = 1 (`TCA_TOTALS`), el IVA va sobre la suma de netos (`docs/inventario/facturas.md`) |
| S3. Decodifica entidades HTML en textos | `app/sales/includes/cart_class.inc:323-328` | Replicar | Comentarios y descripciones se guardan decodificados |
| S4. El INSERT no escapa precio, cantidad ni descuento; el UPDATE sí | `app/sales/includes/db/sales_order_db.inc:63-67`, `:189-195` | Replicar | Sin efecto visible: EF Core usa parámetros |
| S5. Si la `version` no coincide, las líneas se actualizan igual | `app/sales/includes/db/sales_order_db.inc:153-210` | Corregir | Grave: se perdían cambios sin aviso. CA-32 |
| S6. Sin líneas daría error SQL; lo evita la validación previa | `app/sales/includes/db/sales_order_db.inc:165-170` | Replicar | CA-14 |
| S7. Al convertir, la cotización recibe la cantidad editada, no el saldo | `app/sales/includes/cart_class.inc:417`, `app/sales/includes/db/sales_order_db.inc:70-72` | Replicar | CA-20 |
| S8. Cancelar el pedido no revierte `qty_sent` de la cotización | `app/sales/includes/db/sales_order_db.inc:88-106` | Replicar | CA-27 |
| S9. El borrado no revisa pagos asignados | `app/sales/sales_order_entry.php:104`, `:643` | Replicar | Sin efecto: cobros y prepago fuera de alcance |
| S10. «Pagado» se calcula distinto en el listado y en la cabecera | `app/sales/includes/db/sales_order_db.inc:503`, `:248` | Replicar | Sin efecto: cobros fuera de alcance |
| S11. El valor del listado no incluye impuestos; el total guardado sí | `app/sales/includes/db/sales_order_db.inc:472-474` | Replicar | CA-31 |
| S12. Con 0 filas o duplicados, la cabecera no devuelve nada y solo avisa | `app/sales/includes/db/sales_order_db.inc:265-277` | Replicar | Documento inexistente: 404 |
| S13. `NewQuoteToSalesOrder` no valida que el número sea numérico | `app/sales/sales_order_entry.php:97-99` | Replicar | Un número inválido no encuentra documento |
| S14. Al convertir, reemplaza el comentario por «Sales Quotation # n» | `app/sales/sales_order_entry.php:672` | Replicar | CA-30 |
| S15. Un mensaje de error está en inglés | `app/sales/sales_order_entry.php:466` | Replicar | Mismo texto |
| S16. Divide el costo por el tipo de cambio sin comprobar cero | `app/sales/sales_order_entry.php:556` | Replicar | Sin efecto: moneda extranjera fuera de alcance |

## Correcciones pendientes
Fallos graves que hoy se replican y se corregirán cuando sea el momento. El momento está por definir. Hasta que se cambie su fila en «Decisiones», el código los replica.

| Decisión | Fallo | Efecto |
|---|---|---|
| D-01 | Doble IVA en Mayorista | Se cobra de más al cliente |
| D-02 | El exento paga el precio con IVA incluido | Se cobra de más al cliente |
| D-03 | Neto + IVA no suma el total | Descuadre de 1 centavo |
| D-08 | El legado puede repetir un número del sistema nuevo | Documentos con el mismo número |
| S7 | La cotización recibe la cantidad editada, no el saldo | Cantidades erróneas en la cotización |
| S8 | Cancelar el pedido no libera la cotización | La cotización queda consumida |
| S9 | El borrado no revisa pagos asignados | Aplica cuando entren cobros |

## Contrato
Entrada, salida y códigos de error están en `docs/contrato-api.md`, sección «Frente pedidos».

- Corte 1: `POST /api/pedidos`, `POST /api/pedidos/calcular`, `GET /api/pedidos`, `GET /api/pedidos/{numero}`.
- Corte 2: `POST /api/cotizaciones`, `POST /api/cotizaciones/{numero}/pedido`, `PUT` y `DELETE` de pedidos y cotizaciones, `GET /api/cotizaciones` y `GET /api/cotizaciones/{numero}`.
