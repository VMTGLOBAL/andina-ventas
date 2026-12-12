# Spec · Pedidos (cotización y pedido de venta)

Estado: Aprobada
Fuente: inventario del explorador (`docs/inventario/pedidos.md`) y consultas de solo lectura a `fa_legado` del 2026-12-12

## Qué hace hoy el legado
La cotización y el pedido se crean en la misma pantalla (`app/sales/sales_order_entry.php:20-50`) y se guardan en las mismas tablas, `sales_orders` y `sales_order_details`, con `trans_type` 32 o 30 (`app/sales/includes/db/sales_order_db.inc:14-84`). Antes de guardar valida cliente, sucursal, fechas, líneas y stock (`app/sales/sales_order_entry.php:365-474`). El total se calcula en el carrito y en el cálculo de impuestos (`app/sales/includes/cart_class.inc:450-574`, `app/taxes/tax_calc.inc:144-239`). Al pasar una cotización a pedido, suma lo pedido a `qty_sent` de la cotización (`app/sales/includes/db/sales_order_db.inc:71-72`).

## Alcance
- Entra: crear, consultar, listar, modificar y cancelar cotizaciones y pedidos (D-09), y convertir cotización en pedido.
- Se modifican y cancelan solo los documentos creados en el sistema nuevo; `fa_legado` no se escribe.
- Queda fuera: venta de contado, prepago, kits, flete, moneda extranjera, cobros, adjuntos, correo de reposición, auditoría y pantallas (van en `specs/pantallas.md`).
- Pendiente: `specs/base-comun.md` y `docs/contrato-api.md` no existen todavía. Las reglas de precio e IVA y el contrato que necesita este frente están aquí.

## Reglas de dinero del frente
Salen de replicar D-01 a D-04 y S2. Añaden dos redondeos que `CLAUDE.md` no contempla: el del precio derivado y el del neto por línea.

1. Precio de lista: precio base de `0_prices` (Minorista, con IVA) × factor de la lista del cliente, a 2 decimales. No se le quita el IVA.
2. Total de línea: `cantidad × precio × (1 − descuento)`, a 2 decimales.
3. Lista sin IVA incluido: IVA = 15 % de la suma de las líneas gravadas, a 2 decimales. Total = suma de líneas + IVA.
4. Lista con IVA incluido: el neto de cada línea gravada es `total de línea × 100 / 115`, a 2 decimales; IVA = 15 % de la suma de netos, a 2 decimales. Total = suma de líneas.
5. Cliente exento: IVA 0.00 y el mismo precio que los demás clientes de su lista.
6. `subtotal = total − IVA`. Todos los redondeos usan `AwayFromZero` y `decimal`.

## Criterios de aceptación
| Código | Dado | Cuando | Entonces |
|---|---|---|---|
| CA-01 | Un cliente y al menos una línea | Se crea un pedido | Se guarda en `andina_nuevo` y devuelve número, subtotal, IVA y total; no se escribe en `fa_legado` |
| CA-02 | Un cliente y al menos una línea | Se crea una cotización | Igual que CA-01, como cotización |
| CA-03 | Documentos `PED-00003` y `COT-00002` como últimos en los dos sistemas | Se crea un pedido o una cotización | Recibe `PED-00004` o `COT-00003` (el mayor de los dos sistemas + 1) |
| CA-04 | Cliente de lista Minorista | Se agrega `MON-24` | Precio 218.39, con IVA incluido |
| CA-05 | Cliente de lista Mayorista | Se agrega `LAP-14` | Precio 879.75, más IVA (D-01) |
| CA-06 | Cliente exento de lista Minorista | Se agrega `MON-24` | Precio 218.39 e IVA 0.00 (D-02) |
| CA-07 | Producto de tarifa 0 % (`LIB-CONT`) | Se calcula el IVA | Esa línea no genera IVA |
| CA-08 | Cliente con 5 % de descuento (`debtor_no` 2) | Se agregan líneas | Cada línea lleva el 5 % |
| CA-09 | Una línea con cantidad, precio y descuento | Se calcula su total | `cantidad × precio × (1 − descuento)`, a 2 decimales con `AwayFromZero` |
| CA-10 | Precios sin IVA (líneas de DOR-04) | Se calcula el IVA | 327.11 (sobre la suma), no 327.12 |
| CA-11 | Precios con IVA incluido (líneas de DOR-01) | Se calcula el IVA | 4.08 (D-03) |
| CA-12 | Cualquier documento | Se devuelven los montos | `subtotal = total − IVA` |
| CA-13 | Falta cliente, sucursal o fecha | Se guarda | Se rechaza con un mensaje |
| CA-14 | Ninguna línea | Se guarda | Se rechaza |
| CA-15 | Cantidad negativa o descuento fuera de 0-100 % | Se guarda | Se rechaza |
| CA-16 | Cliente o producto inexistente | Se guarda | Se rechaza y no se crea nada |
| CA-17 | Stock insuficiente y `allow_negative_stock` = 0 | Se guarda un pedido o una cotización | Se rechaza |
| CA-18 | Fecha de entrega o validez anterior a la del documento | Se guarda | Se rechaza |
| CA-19 | Venta a crédito sin destinatario de entrega, o pedido sin dirección | Se guarda | Se rechaza; la cotización no exige dirección |
| CA-20 | Una cotización del sistema nuevo | Se convierte en pedido | El pedido copia las cantidades pendientes y la cotización suma lo pedido, incluida la cantidad editada (S7) |
| CA-21 | Cliente en espera (`dissallow_invoices`) | Se elige como cliente | Se muestra el error. **Por verificar:** si además impide guardar (D-06) |
| CA-22 | Precio menor que el costo estándar | Se guarda | Se guarda y devuelve un aviso |
| CA-23 | Cotizaciones vencidas, convertidas o documentos de valor 0 | Se lista | No aparecen, salvo que se pida ver todo |
| CA-24 | Cliente Mayorista | Se agrega `MON-24` | Precio 196.55: 218.39 × 0.9 a 2 decimales (D-04) |
| CA-25 | Sucursal, precio o descuento indicados por el vendedor | Se guarda | Se usan esos valores; si no vienen, precio de lista y descuento del cliente (D-05) |
| CA-26 | Un pedido con cantidades entregadas | Se baja una cantidad por debajo de lo entregado | Se rechaza |
| CA-27 | Un pedido sin entregas | Se cancela | Se borra; la cotización de origen conserva su `qty_sent` (S8) |
| CA-28 | Un pedido con entregas | Se cancela | Se cierra: la cantidad queda igual a lo entregado |
| CA-29 | Una cotización guardada | Se cancela | Se borra |
| CA-30 | Una cotización | Se convierte en pedido | El comentario del pedido es «Sales Quotation # n» (S14) |
| CA-31 | Documentos con IVA aparte | Se lista | El valor mostrado no incluye impuestos (S11) |
| CA-32 | Dos usuarios abren el mismo pedido o cotización y uno ya guardó | El otro guarda con la `version` anterior | Se rechaza con 409 y no cambia ni la cabecera ni las líneas (S5) |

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
| D-05. El vendedor elige sucursal y puede cambiar precio y descuento | `app/sales/sales_order_entry.php:371-389`, `:607-608` | Replicar | Campos opcionales en el contrato |
| D-06. Cliente en espera: muestra un error en la cabecera | `app/sales/includes/ui/sales_order_ui.inc:82-83` | Replicar | Falta verificar si impide guardar |
| D-07. Convertir una cotización actualiza su `qty_sent` | `app/sales/includes/db/sales_order_db.inc:71-72` | Replicar solo en cotizaciones del sistema nuevo | No se puede escribir en `fa_legado`; las cotizaciones del legado se convierten en el legado |
| D-08. La numeración sigue el formato `PED-{00001}` y `COT-{00001}` | `0_reflines` | Replicar | El legado no ve los números del sistema nuevo y puede repetirlos |
| D-09. Permite modificar y cancelar (cierra si hubo entregas, borra si no) | `app/sales/sales_order_entry.php:617-655` | Replicar | Solo documentos del sistema nuevo |
| S1. En CHF redondea a 0.05 el impuesto que ocupa una posición fija | `app/sales/includes/cart_class.inc:524-528` | Replicar | Sin efecto: moneda extranjera fuera de alcance |
| S2. El inventario dice que redondea el IVA por línea; los datos muestran redondeo sobre la suma (`PED-00001` = 2507.87, no 2507.88) | `app/taxes/tax_calc.inc:187-190`, `:231-236` | Replicar lo que muestran los datos | `tax_algorithm` = 1; falta confirmar el modo en el código |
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
`POST /api/pedidos` sale de lo que llama la paridad (`tests/Andina.Ventas.Paridad/ApiNuevo.cs`); el resto es propuesta.

| Método y ruta | Entrada | Salida |
|---|---|---|
| `GET /api/salud` | | 200 |
| `POST /api/pedidos` | `cliente` (`debtor_no`), `lineas[]` con `producto` (`stock_id`) y `cantidad`; opcionales `sucursal`, `fechaEntrega`, y `precio` y `descuento` por línea | `numero`, `subtotal`, `iva`, `total`, `avisos[]` |
| `POST /api/cotizaciones` | Igual, con `validaHasta` | Igual |
| `POST /api/cotizaciones/{numero}/pedido` | `lineas[]` (opcional, para editar cantidades) | El pedido creado |
| `PUT /api/pedidos/{numero}`, `PUT /api/cotizaciones/{numero}` | Igual que al crear, con `version` | Documento actualizado con la nueva `version`; 409 si la enviada es anterior |
| `DELETE /api/pedidos/{numero}`, `DELETE /api/cotizaciones/{numero}` | | 204 |
| `GET /api/pedidos`, `GET /api/cotizaciones` | `todos` (opcional) | Lista |
| `GET /api/pedidos/{numero}`, `GET /api/cotizaciones/{numero}` | | Documento con sus líneas y su `version` |

Los errores de negocio responden 400 con un mensaje.
