# Spec · Facturas

Estado: Aprobada
Fuente: inventario del explorador del 2026-12-12 (`docs/inventario/facturas.md`) y `docs/contrato-api.md`
Revisión del 2026-12-16: se agrega CA-13 (total 0) y F-07 pasa a corregirse (CA-43 de `specs/pedidos.md`).

## Qué hace hoy el legado
La factura sale de una entrega (`app/sales/customer_invoice.php:110-139`) o de la «factura directa» (`app/sales/sales_order_entry.php:67-69`), que crea de una vez el pedido, la entrega y la factura (`app/sales/includes/cart_class.inc:303-322`). `write_sales_invoice` guarda la cabecera en `debtor_trans` (tipo 10), las líneas y el IVA en `trans_tax_details` (`app/sales/includes/db/sales_invoice_db.inc:15-222`). El número sale del patrón `001-001-{000000001}` más el mayor existente (`app/includes/references.inc:175-190`). Facturar no cambia el pedido: sube `qty_done` de la entrega; el pedido no tiene columna de estado.

## Alcance
- Entra: facturar un pedido completo del sistema nuevo, numerar la factura, y listar y consultar facturas. Si el pedido no tiene entrega, se crea al facturar.
- Queda fuera: facturas parciales, modificar o anular facturas, facturar pedidos del legado, asientos contables, cobros y pago de contado, prepago, flete, kits y moneda extranjera.
- No se escribe en `fa_legado`: ni la factura ni movimientos de stock ni asientos.

## Criterios de aceptación
| Código | Dado | Cuando | Entonces | Corte |
|---|---|---|---|---|
| CA-01 | Un pedido Pendiente del sistema nuevo | Se llama a `POST /api/pedidos/{numero}/factura` | 201 con `numero`, `pedido`, `subtotal`, `iva`, `total` y `estadoPedido` «Facturado»; la factura queda en `andina_nuevo` y nada se escribe en `fa_legado` | 1 |
| CA-02 | Un pedido Pendiente, sin entrega | Se factura | Se crea primero su entrega completa y después la factura, en una sola transacción: o quedan las dos o ninguna | 1 |
| CA-03 | Un pedido Entregado | Se factura | La factura usa la entrega que ya existe y no crea otra | 1 |
| CA-04 | La última factura es `001-001-000000004` en los dos sistemas | Se factura | Recibe `001-001-000000005`: el mayor de los dos sistemas + 1, con el patrón de `0_reflines` | 1 |
| CA-05 | Un pedido con sus montos calculados | Se factura | Subtotal, IVA y total de la factura son los del pedido, con las reglas de dinero de `specs/base-comun.md` | 1 |
| CA-06 | Los cuatro casos dorados (cliente y líneas de DOR-01 a DOR-04) | Se crea el pedido y se factura | Subtotal, IVA y total de la tabla de abajo, al centavo | 1 |
| CA-07 | Un pedido Facturado | Se vuelve a facturar | 409 con «El pedido ya está facturado» y no se crea nada | 1 |
| CA-08 | Un número de pedido que no existe | Se factura | 404 | 1 |
| CA-09 | Un pedido facturado | Se consulta | Las líneas de la factura traen producto, descripción, unidad, cantidad, precio, descuento e importe del pedido, y el detalle `ivaIncluido` y `sumaLineas` | 1 |
| CA-10 | Facturas de varias fechas | `GET /api/facturas` | De la más nueva a la más vieja, con número, pedido, nombre del cliente, fecha y total | 1 |
| CA-11 | Una factura guardada | `GET /api/facturas/{numero}` | Lo de la lista más subtotal, IVA, `estadoPedido` y líneas; 404 si no existe | 1 |
| CA-12 | Dos facturas pedidas a la vez | Se guardan | Ninguna repite número: el número es único en `andina_nuevo` y la segunda reintenta con el siguiente | 2 |
| CA-13 | Un pedido Pendiente o Entregado cuyo total es 0 o menor, por ejemplo uno guardado antes de CA-44 de `specs/pedidos.md` | Se factura | 422 con «El total debe ser mayor que 0»; no se crea la factura ni la entrega automática, no se consume ningún número y el pedido conserva su estado | 1 |

## Casos dorados
De `docs/casos-dorados.md`. Son los escenarios de `tests/Andina.Ventas.Paridad/escenarios.json`.

| Caso | `debtor_no` y líneas | Subtotal | IVA | Total |
|---|---|---|---|---|
| DOR-01 | 8: `LIB-CONT` 2, `PAP-A4` 3, `MOU-INAL` 1 | 63.24 | 4.08 | 67.32 |
| DOR-02 | 2: `TON-85A` 20, `PAP-A4` 60, `TEC-USB` 15 | 1278.46 | 191.77 | 1470.23 |
| DOR-03 | 4: `MON-24` 1, `SRV-INST` 2 | 275.89 | 0.00 | 275.89 |
| DOR-04 | 1: `LAP-14` 2, `MON-24` 2, `CAB-HDMI` 4 | 2180.76 | 327.11 | 2507.87 |

## Decisiones
Decisiones aprobadas el 2026-12-12.

| Comportamiento del legado | Evidencia | Decisión (replicar o corregir) | Por qué |
|---|---|---|---|
| F-01. La factura directa crea pedido, entrega y factura de una vez | `app/sales/includes/cart_class.inc:303-322`; pedidos 3 y 4 | Replicar el resultado: facturar un pedido sin entrega crea la entrega (CA-02) | Es lo que compara la paridad; el pedido se crea antes, con `POST /api/pedidos` |
| F-02. El pedido no tiene estado; «facturado» se deduce de las cantidades | `app/sales/includes/db/sales_order_db.inc:554`; `invoiced` = 0 siempre | Corregir: el pedido nuevo guarda su estado (Pendiente, Entregado, Facturado) | El contrato y las pantallas lo muestran; la paridad deduce el del legado igual que hoy |
| F-03. Número: patrón de `reflines` + mayor existente | `app/includes/references.inc:175-190` | Replicar, tomando el mayor de los dos sistemas (CA-04) | El sistema nuevo no repite un número del legado |
| F-04. El legado no ve los números del sistema nuevo y puede repetirlos | Los dos numeran por separado | Replicar | Ya está en «Correcciones pendientes» de `specs/pedidos.md` (D-08) |
| F-05. El número de una factura anulada se puede reutilizar (S3) | `app/includes/references.inc:183` | Replicar | Sin efecto: anular queda fuera |
| F-06. Con IVA incluido, `ov_gst` = 0 y el IVA va solo en `trans_tax_details` (R13, S2) | Facturas 3 y 4 | Corregir: la factura nueva guarda su IVA en un solo campo | Solo cambia dónde se guarda; el valor es el mismo (4.08) |
| F-07. Cliente en espera: el aviso llega después de procesar; no impide facturar (S1) | `app/sales/customer_invoice.php:355`, `:505-511` | Corregir (2026-12-16): se vuelve a revisar el bloqueo al facturar | El cliente se puede bloquear después de creado el pedido. CA-43 de `specs/pedidos.md` |
| F-08. `sales_order_details.invoiced` nunca se actualiza (S6) | Datos: 0 en todas las líneas | Corregir | No se usa ese campo; el estado del pedido lo reemplaza |
| F-09. La factura mueve stock (por su entrega) y genera asientos contables | `app/sales/includes/db/sales_invoice_db.inc:136-186`; `0_stock_moves` | Fuera de alcance | No se puede escribir en `fa_legado`; ver «Correcciones pendientes» |
| F-10. Solo se valida stock en la entrega y en la factura directa (R12) | `app/sales/includes/cart_class.inc:581-586` | Corte 2, junto con CA-17 de pedidos | El flujo feliz no lo necesita |
| F-11. Textos pasan por `html_entity_decode` (S7) | `app/sales/includes/cart_class.inc:323-327` | Replicar | La base común ya entrega los textos decodificados |

## Correcciones pendientes
| Decisión | Fallo o límite | Efecto |
|---|---|---|
| F-09 | Las ventas del sistema nuevo no descuentan stock ni generan asientos en el legado | Mientras convivan, el inventario y la contabilidad del legado no ven estas ventas |
| F-04 | El legado puede repetir un número del sistema nuevo | Documentos con el mismo número |

## Contrato
En `docs/contrato-api.md`, sección «Frente facturas»: `POST /api/pedidos/{numero}/factura`, `GET /api/facturas`, `GET /api/facturas/{numero}`.
