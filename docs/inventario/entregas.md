## Inventario: frente «entregas» (nota de entrega, tipo 13), FrontAccounting 2.4.20

Informe del subagente `explorador-legado` del 2026-12-12. Cada regla dice si se verificó en datos o solo en el código.

## Archivos
- `app/sales/customer_delivery.php:91-151`: carga el pedido o la entrega en `$_SESSION['Items']` y bloquea si no hay líneas pendientes o hay prepago sin liberar (`:97-109`).
- `app/sales/customer_delivery.php:155-212` `check_data()`: fecha, vencimiento, referencia, flete, cantidades, stock.
- `app/sales/customer_delivery.php:247-279` `check_quantities()`: rango de cantidad por línea.
- `app/sales/customer_delivery.php:283-314`: proceso POST: `bo_policy`, `write()`, redirección `AddedID/UpdatedID`.
- `app/sales/customer_delivery.php:408-415`: cliente en espera: corta el render del formulario.
- `app/sales/includes/cart_class.inc:288-345` `write()`: el alta directa crea el padre 'auto' (`:303-322`) y despacha a `write_sales_delivery` (`:335`).
- `app/sales/includes/cart_class.inc:441-531`: totales de despacho, `get_taxes()`; `check_qoh()` en `:581-609`.
- `app/sales/includes/db/sales_delivery_db.inc:15-205` `write_sales_delivery()`: escribe `debtor_trans`, líneas, stock, impuestos y cierre.
- `app/sales/includes/db/sales_delivery_db.inc:221-255` `void_sales_delivery()`: revierte `qty_sent`.
- `app/sales/includes/sales_db.inc:172-196` `update_parent_line()`: `qty_sent += delta`; `quantity += delta` si es 'auto'.
- `app/sales/includes/db/sales_order_db.inc:357-384` `sales_order_has_deliveries()`, `close_sales_order()`.
- `app/sales/includes/db/cust_trans_db.inc:56-115` `write_customer_trans()`: INSERT/UPDATE de `debtor_trans` con `ov_*`.
- `app/sales/includes/db/cust_trans_details_db.inc:59-83`: línea de `debtor_trans_details`.
- `app/sales/sales_order_entry.php:62-69`: `NewDelivery=0` y `NewInvoice=0` llaman a `create_cart()`.
- `app/includes/references.inc:231-253` `get_next()`; `:358-378` `save()` escribe en `refs`.
- `app/includes/types.inc:61-83`: cadena padre-hijo: pedido (30) > entrega (13) > factura (10).
- `app/includes/ui/ui_lists.inc:2192-2200`: opciones de política de saldo ('' y 'CAN').

## Tablas (columnas confirmadas en la base)
- `0_debtor_trans` (type=13): `trans_no`, `reference`, `debtor_no`, `branch_code`, `tran_date`, `due_date`, `order_`, `tpe`, `ov_amount`, `ov_discount`, `ov_gst`, `ov_freight`, `ov_freight_tax`, `tax_included`, `prep_amount`, `ship_via`, `rate`, `alloc`, `dimension_id`, `dimension2_id`, `payment_terms`, `version`.
- `0_debtor_trans_details` (debtor_trans_type=13): `debtor_trans_no`, `stock_id`, `quantity`, `unit_price`, `unit_tax`, `discount_percent`, `standard_cost`, `src_id` (= `sales_order_details.id`), `qty_done` (lo facturado).
- `0_sales_order_details`: `id`, `order_no`, `trans_type`, `quantity`, `qty_sent`, `invoiced`, `unit_price`.
- `0_sales_orders`: `order_no`, `trans_type` (30 pedido, 32 cotización), `reference`, `debtor_no`, `ord_date`, `delivery_date`, `freight_cost`, `total`, `prep_amount`. No tiene `tax_included`.
- `0_stock_moves`: `type`, `trans_no`, `reference`, `qty` (negativa en entregas).
- `0_refs`: `id` (= `trans_no`), `type`, `reference`. `0_reflines`: `trans_type`, `prefix`, `pattern`, `default`.
- Escribe también `0_trans_tax_details`, `0_gl_trans` y `0_comments` (solo código; fuera de alcance).

## Reglas de negocio
- R1. Alta: cantidad entre 0 y (pedido − `qty_done`) (`customer_delivery.php:251-262`). (solo código; los datos no exceden lo pendiente)
- R2. Edición: cantidad entre `qty_done` (ya facturado) y `quantity` (`customer_delivery.php:253-256`). (solo código)
- R3. Stock: si `allow_negative_stock=0` y `check_qoh()` encuentra faltante, bloquea (`customer_delivery.php:205-209`; `cart_class.inc:581-609`). (solo código)
- R4. Fecha válida y dentro de un año fiscal abierto; vencimiento válido (`customer_delivery.php:159-175`). (solo código)
- R5. Referencia obligatoria en el alta; si ya existe devuelve -1 (`customer_delivery.php:177-183`, `:298-301`; `cart_class.inc:293-302`). (solo código)
- R6. Flete no negativo; sin cantidades y sin flete, rechaza (`customer_delivery.php:184-197`). (solo código)
- R7. Cliente en espera (`credit_status.dissallow_invoices`): mensaje y corte del formulario, sin validación en el POST. Ver S1.
- R8. Política de saldo: '' = back order, no cierra el pedido; 'CAN' = cierra: `quantity := qty_sent` (`customer_delivery.php:286-290`; `sales_delivery_db.inc:181-184`; `sales_order_db.inc:376-384`). El pedido 2 queda abierto (100 pedidas, 60 enviadas). (verificada en datos)
- R9. Al grabar, `qty_sent` suma la diferencia nueva − anterior (`sales_delivery_db.inc:92-94`; `sales_db.inc:183-184`). Pedido 2, `PAP-A4`, `qty_sent=60`. (verificada en datos)
- R10. Pedido entregado por completo = `qty_sent = quantity` en todas sus líneas; no hay campo de estado. El listado de pendientes filtra `qty_sent < quantity` (`sales_order_db.inc:554`). Los pedidos 1, 3 y 4 lo cumplen. (verificada en datos)
- R11. Numeración: patrón `NE-{000001}` (`reflines`, default); la referencia se guarda en `refs` con `id = trans_no`. `NE-000001` y `NE-000002` en `0_refs`. (verificada en datos)
- R12. Alta directa: referencia 'auto', no se guarda en `refs` (`references.inc:360-361`). Las entregas 3 y 4 son 'auto' y no tienen fila en `refs`. (verificada en datos)
- R13. Alta directa (`NewDelivery=0` o `NewInvoice=0`): `write()` crea primero el pedido 'auto' y luego la entrega 'auto', en una misma transacción (`cart_class.inc:292`, `:303-322`, `:344`). Pedidos 3 y 4 (`trans_type` 30, 'auto') con entregas 3 y 4 y facturas 3 y 4. (verificada en datos)
- R14. Movimiento de stock por línea con `qty` negativa y `standard_cost` (`sales_delivery_db.inc:96-100`). Sumas -8, -95, -6, -3. (verificada en datos)
- R15. Anular una entrega resta de `qty_sent` (`sales_delivery_db.inc:221-251`). (solo código)

## Cálculos de dinero
- Precio de línea = `price`, sin redondeo (`cart_class.inc:736-738`).
- Importe de línea = `round(qty_dispatched × price × (1 − discount_percent), user_price_dec)` (`cart_class.inc:466-470`). El descuento es fracción (0.05).
- `ov_amount` = suma de importes de línea (`sales_delivery_db.inc:30`). El flete va aparte, en `ov_freight`.
- Base de impuesto por línea = `round(qty × price × (1 − descuento), dec)` (`cart_class.inc:514-519`). Luego `get_tax_for_items()` con el flete.
- `ov_gst` = suma de `round(Value, user_price_dec)` − `ov_freight_tax` si `tax_included=0`; si `tax_included=1`, `ov_gst = 0` (`sales_delivery_db.inc:36-49`).
- `unit_tax` de la línea = (precio con impuesto − precio sin impuesto) × qty / qty (`sales_delivery_db.inc:79-87`).
- Total de pantalla = `ov_amount` + flete + impuesto (`customer_delivery.php:503-512`).
- Entrega 2: 20×41.3×0.95 = 784.70; 60×4.91×0.95 = 279.87; 15×15.01×0.95 = 213.89; suma = `ov_amount` 1278.46; `ov_gst` = 191.77 (15 % de 1278.46). (verificada en datos)
- Entrega 1 + pedido 1: 2180.76 + 327.11 = 2507.87 = total del pedido. (verificada en datos)

## Sospechas
- S1. Cliente en espera: `customer_delivery.php:408-415` corta el render, pero el POST (`:283-296`) se procesa antes sin revisar `dissallow_invoices`. (solo código)
- S2. Entrega 1: `ov_gst` 327.11 frente a Σ `unit_tax × qty` = 327.12. El IVA del documento se calcula sobre el total y la línea no se redondea. (verificada en datos)
- S3. `unit_tax` guardado con 3 y 13 decimales (131.965; 2.2513333333333) en las entregas 1 y 2. (verificada en datos)
- S4. Entrega 3 con `tax_included=1`: `ov_gst=0`, pero `unit_tax` de `PAP-A4` y `MOU-INAL` es 0.7133 y 1.95. Puede ser normal; no se comprobó el cálculo con impuesto incluido. (verificada en datos)
- S5. `cart_class.inc:323-327` aplica `html_entity_decode` a referencia, comentarios y descripciones, con `@` que silencia errores. (solo código)
- S6. Con `ref_no_auto_increase` activo, `write()` cambia la referencia en silencio (`cart_class.inc:295-296`). (solo código)
- S7. El pedido 2 (`PED-00002`, cliente 2) y `COT-00002` (cliente 5) tienen clientes distintos. No se comprobó si es lo esperado. (verificada en datos)

Fuera de alcance: asientos `gl_trans` (`sales_delivery_db.inc:122-178`), costo promedio (`:82`), flete (`cart_class.inc:208-217`), kits (no revisados), moneda extranjera (`rate` y ajuste CHF en `cart_class.inc:525-529`).
