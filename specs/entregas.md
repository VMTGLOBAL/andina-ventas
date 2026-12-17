# Spec · Entregas (nota de entrega)

Estado: Aprobada
Fuente: inventario del explorador del 2026-12-12 (`docs/inventario/entregas.md`) y `docs/contrato-api.md`
Revisión del 2026-12-16: se agrega CA-08 (cliente bloqueado) y E-07 pasa a corregirse.

## Qué hace hoy el legado
La entrega despacha un pedido (`app/sales/customer_delivery.php:91-151`): valida fecha, referencia, cantidades y stock (`:155-212`), y `write_sales_delivery` guarda la cabecera en `debtor_trans` (tipo 13), sus líneas, el movimiento de stock y suma `qty_sent` en el pedido (`app/sales/includes/db/sales_delivery_db.inc:15-205`). Se numera `NE-{000001}`, salvo la que crea la factura directa, que queda con referencia 'auto'. Un pedido está entregado cuando `qty_sent = quantity` en todas sus líneas; no hay campo de estado.

## Alcance
- Entra: entregar un pedido completo del sistema nuevo y numerar la entrega. La usan el botón «Entregar» (CA-P18 de `specs/pantallas.md`) y la factura, cuando el pedido no tiene entrega (CA-02 de `specs/facturas.md`).
- Queda fuera: entregas parciales y saldo pendiente (back order), modificar o anular entregas, lista y detalle de entregas, control de stock, movimientos de stock, flete, asientos contables, kits y moneda extranjera.
- No se escribe en `fa_legado`.

## Criterios de aceptación
| Código | Dado | Cuando | Entonces |
|---|---|---|---|
| CA-01 | Un pedido Pendiente del sistema nuevo | Se llama a `POST /api/pedidos/{numero}/entrega` | 201 con `numero`, `pedido` y `estadoPedido` «Entregado»; la entrega queda en `andina_nuevo` con todas las líneas y cantidades del pedido |
| CA-02 | La última entrega numerada es `NE-000002` en el legado y ninguna en el sistema nuevo | Se entrega | Recibe `NE-000003`: el mayor de los dos sistemas + 1, con el patrón de `0_reflines` |
| CA-03 | Una entrega creada | Se consultan sus montos | Subtotal, IVA y total son los del pedido, con las reglas de dinero de `specs/base-comun.md` |
| CA-04 | Un pedido Entregado o Facturado | Se entrega otra vez | 409 con «El pedido ya está entregado» y no se crea nada |
| CA-05 | Un número de pedido que no existe | Se entrega | 404 |
| CA-06 | Cualquier entrega | Se guarda | No se escribe en `fa_legado`: ni `debtor_trans` ni `stock_moves` ni `sales_order_details` |
| CA-07 | Un pedido Pendiente | Se factura sin entregar antes | La entrega que crea la factura es igual a la de CA-01 y lleva su número `NE-…` |
| CA-08 | Un pedido Pendiente cuyo cliente, en el momento de entregar, está bloqueado en el legado o ya no está activo | Se entrega | 422 con «El cliente está bloqueado», o «El cliente no existe» si ya no está activo; no se crea la entrega, no se consume número y el pedido sigue Pendiente |

## Casos dorados
Ninguno propio. La entrega 2 del legado confirma el cálculo (`ov_amount` 1278.46, IVA 191.77, las líneas de DOR-02) y la 1 el de DOR-04 (2180.76 y 327.11).

## Decisiones
Decisiones aprobadas el 2026-12-12.

| Comportamiento del legado | Evidencia | Decisión (replicar o corregir) | Por qué |
|---|---|---|---|
| E-01. Numeración `NE-{000001}` | `0_reflines`; `NE-000001` y `NE-000002` en `0_refs` | Replicar, tomando el mayor de los dos sistemas (CA-02) | El sistema nuevo no repite un número del legado |
| E-02. La entrega de una factura directa queda con referencia 'auto', sin número (R12) | Entregas 3 y 4 | Corregir: toda entrega lleva número (CA-07) | Un documento sin número no se puede buscar; la paridad no compara el número de entrega |
| E-03. «Entregado» se deduce de `qty_sent = quantity` (R10) | `app/sales/includes/db/sales_order_db.inc:554` | Corregir: el pedido nuevo guarda su estado | Igual que F-02 de `specs/facturas.md` |
| E-04. Permite entregar una parte y dejar saldo o cerrar el pedido (R8) | `app/sales/customer_delivery.php:286-290`; pedido 2 | Fuera de alcance: solo entrega completa | El flujo feliz y la paridad usan la entrega completa |
| E-05. Valida stock si `allow_negative_stock` = 0 (R3) | `app/sales/customer_delivery.php:205-209` | Corte 2, junto con CA-17 de pedidos | El flujo feliz no lo necesita |
| E-06. Mueve stock con cantidad negativa (R14) | `app/sales/includes/db/sales_delivery_db.inc:96-100` | Fuera de alcance | No se puede escribir en `fa_legado`; ver F-09 de `specs/facturas.md` |
| E-07. Cliente en espera: corta el formulario pero el POST se procesa antes (S1) | `app/sales/customer_delivery.php:283-296`, `:408-415` | Corregir (2026-12-16): se vuelve a revisar el bloqueo al entregar | CA-08. Igual que F-07 |
| E-08. `unit_tax` se guarda con 3 a 13 decimales (S3) | Entregas 1 y 2 | Corregir: no se guarda IVA por línea | El IVA es del documento (reglas de dinero) |
| E-09. Con IVA incluido, `ov_gst` = 0 (S4) | Entrega 3 | Corregir: un solo campo de IVA | Igual que F-06 |
| E-10. Con `ref_no_auto_increase`, cambia la referencia en silencio (S6) | `app/sales/includes/cart_class.inc:295-296` | Replicar | Sin efecto: el número lo asigna el sistema |
| E-11. `PED-00002` y `COT-00002` tienen clientes distintos (S7) | Datos | Sin decisión | Es un dato del legado; no afecta a este frente |

## Contrato
En `docs/contrato-api.md`, sección «Frente entregas»: `POST /api/pedidos/{numero}/entrega`.
