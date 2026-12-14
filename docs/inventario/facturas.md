## Inventario: frente «facturas» (factura de venta, tipo 10), FrontAccounting 2.4.20

Informe del subagente `explorador-legado` del 2026-12-12. Cada regla dice si se verificó en datos o solo en el código.

## Archivos
- `app/sales/customer_invoice.php:110-139`: entrada desde una entrega (`DeliveryNumber`/`BatchInvoice`) o `ModifyInvoice`; `:125-129` sin cantidades pendientes.
- `app/sales/customer_invoice.php:184-186`, `:197-228` `check_quantities` (rango de cantidades); `:245-267` `copy_to_cart`; `:290-352` `check_data` (validaciones); `:355-378` proceso y `meta_forward`; `:505-511` chequeo de cliente en espera (solo pantalla).
- `app/sales/sales_order_entry.php:67-69` `NewInvoice` (factura directa); `:365-404` `can_process`; `:483-488` `ProcessOrder` → `write(1)`.
- `app/sales/includes/cart_class.inc:141` número de referencia al crear el carrito; `:150-152` cantidad pendiente al leer la entrega; `:288-347` `write()`; `:303-322` crea el pedido y la entrega padre en la factura directa; `:450-472` totales de línea; `:507-531` `get_taxes`; `:581-586` `check_qoh`.
- `app/sales/includes/db/sales_invoice_db.inc:15-222` `write_sales_invoice` (totales, IVA, cabecera, líneas, actualiza el padre); `:120-127` `update_parent_line`.
- `app/sales/includes/db/cust_trans_db.inc:56-97` `write_customer_trans` (INSERT en `debtor_trans`); `:126` fórmula del total.
- `app/sales/includes/db/cust_trans_details_db.inc:59-83`: líneas de la factura.
- `app/sales/includes/sales_db.inc:172-196` `update_parent_line` (`qty_done` de la entrega o `qty_sent` del pedido).
- `app/sales/includes/db/sales_delivery_db.inc:93`: la entrega actualiza `qty_sent` del pedido.
- `app/sales/includes/db/sales_order_db.inc:579-587` `update_prepaid_so_line` (solo prepago); `:602-609` `is_sales_order_started`.
- `app/taxes/tax_calc.inc:22-55` precio sin IVA; `:60-91` precio con IVA; `:144-238` `get_tax_for_items` (IVA según el algoritmo).
- `app/includes/references.inc:175-190` `_parse_next` (número MAX+1); `:198-234` `is_new_reference`; `:239-253` `get_next`.
- `app/includes/types.inc:21`, `:24`, `:45-46` tipos (10, 13, 30, 32); `:242-243` `TCA_TOTALS=1`, `TCA_LINES=2`.
- `app/includes/current_user.inc:299` `round2`.

## Tablas (columnas confirmadas en la base)
- `0_debtor_trans` (type=10): `trans_no`, `reference`, `debtor_no`, `branch_code`, `tran_date`, `due_date`, `tpe`, `order_`, `ov_amount`, `ov_gst`, `ov_freight`, `ov_freight_tax`, `ov_discount`, `alloc`, `prep_amount`, `rate`, `ship_via`, `dimension_id`, `dimension2_id`, `payment_terms`, `tax_included`.
- `0_debtor_trans_details` (debtor_trans_type 10): `debtor_trans_no`, `stock_id`, `description`, `quantity`, `unit_price`, `unit_tax`, `discount_percent`, `standard_cost`, `src_id` (apunta a la línea de la entrega), `qty_done`.
- `0_debtor_trans_details` (tipo 13, entrega): `qty_done` sube al facturar (`update_parent_line`).
- `0_trans_tax_details`: `trans_type`, `trans_no`, `tax_type_id`, `rate`, `included_in_price`, `net_amount`, `amount`.
- `0_sales_order_details`: `order_no`, `trans_type` (30 pedido, 32 cotización), `stk_code`, `quantity`, `qty_sent`, `invoiced`, `unit_price`, `discount_percent`.
- `0_sales_orders`: `order_no`, `trans_type`, `reference`, `debtor_no`, `total`, `freight_cost`, `prep_amount`, `payment_terms`. No tiene columna de estado.
- `0_reflines` (trans_type=10): `prefix`, `pattern`, `default`, `inactive`. Patrón actual: `001-001-{000000001}`.
- `0_refs`: `type`, `id`, `reference`.
- `0_sys_prefs`: `tax_algorithm` = 1 (`TCA_TOTALS`).

## Reglas de negocio
- R1. Factura desde entrega: la cantidad pendiente de cada línea es `quantity − qty_done` de la entrega (`cart_class.inc:151-152`). (solo código)
- R2. Factura directa: `write()` crea primero el pedido (30) y luego la entrega (13), los dos con referencia 'auto', y después la factura (`cart_class.inc:303-322`). Los pedidos 3 y 4 y las entregas 3 y 4 tienen 'auto' y no tienen `PED` en `0_refs`. (verificada en datos)
- R3. Número de factura: patrón de `reflines` + MAX+1 de las facturas no anuladas (`references.inc:175-190`, `:239-252`). Se asigna al crear el carrito (`cart_class.inc:141`). Patrón `001-001-{000000001}`; `0_refs` tipo 10 = 1..4 coincide con `0_debtor_trans`. (verificada en datos)
- R4. Referencia en uso: si ya existe y `ref_no_auto_increase` está apagada, `write()` devuelve -1 (`cart_class.inc:293-301`; `customer_invoice.php:363-366`). (solo código)
- R5. Validaciones de la factura (`customer_invoice.php:290-352`): fecha válida y dentro del ejercicio abierto (`:296-306`); vencimiento válido (`:309-313`); referencia válida (`:315-321`); flete numérico (`:329-333`); al menos una cantidad > 0 (`:335-338`); cantidades (`:340-343`). (solo código)
- R6. Rango de cantidad: factura nueva, `0 <= qty <= quantity − qty_done` (`customer_invoice.php:205-208`); edición, `qty_done <= qty <= quantity` (`:202-204`). (solo código)
- R7. Pedido sin pendiente: las líneas ya facturadas se omiten (`customer_invoice.php:542-543`). (solo código)
- R8. Al facturar cambia la entrega: su `qty_done` sube por la cantidad facturada (`sales_invoice_db.inc:120-127`). Entregas con `qty_done = quantity`. (verificada en datos)
- R9. Al facturar **no** cambia el pedido: `qty_sent` se mueve al despachar (`sales_delivery_db.inc:93`) e `invoiced` solo se toca en prepago (`sales_order_db.inc:579-587`). `invoiced = 0` en todas las líneas (verificada en datos). No hay marca de «pedido facturado»: se deduce de `qty_sent < quantity` (`sales_order_db.inc:554`). (la deducción, solo código)
- R10. El pedido de una factura directa queda con `qty_sent = quantity` y referencia 'auto' (`cart_class.inc:303-322`). Pedidos 3 y 4. (verificada en datos)
- R11. Cliente en espera (`dissallow_invoices`): solo se muestra el error en pantalla (`customer_invoice.php:505-511`; `sales_order_ui.inc:356-357`). Ver S1. (solo código)
- R12. Stock negativo: solo se controla en la entrega y en la factura directa (`cart_class.inc:581-586`; `sales_order_entry.php:400`). (solo código)
- R13. Con IVA incluido, `ov_gst = 0` y el IVA queda solo en `0_trans_tax_details` (`sales_invoice_db.inc:58-64`). Facturas 3 y 4 con `ov_gst = 0`. (verificada en datos)

## Cálculos de dinero
- Línea: `round(qty × precio × (1 − descuento), dec)` (`cart_class.inc:462-472`). El descuento se guarda como fracción (0.05). Factura 2, `TON-85A` = 20 × 41.30 × 0.95 = 784.70. (verificada en datos)
- Subtotal `ov_amount` = suma de líneas (`sales_invoice_db.inc:38`). Factura 1 = 2180.76. (verificada en datos)
- Base del IVA con `TCA_TOTALS`: sin IVA incluido, `Net` = suma de los importes de línea; con IVA incluido, `Net` = suma de `round2(importe × 100 / (100 + tasa))` (`tax_calc.inc:182-192`, `:231-236`).
- IVA por tipo: `Value = round2(Net × rate / 100)` (`tax_calc.inc:234`). `ov_gst` = suma de `Value`; sin IVA incluido, se resta el IVA del flete (`sales_invoice_db.inc:50-59`).
- Total = `ov_amount + ov_gst + ov_freight + ov_freight_tax + ov_discount` (`cust_trans_db.inc:126`). Factura 1 = 2180.76 + 327.11 = 2507.87 = total del pedido 1. (verificada en datos)
- Redondeo del IVA: **sobre la suma de netos, no por línea**. Factura 1: 2180.76 × 15 / 100 = 327.114 → 327.11 (por línea daría 327.12). Factura 3 (IVA incluido): `Net` 27.23 → IVA 4.08 (por línea daría 4.09). (verificada en datos)

## Sospechas
- S1. El chequeo de cliente en espera llega después del proceso en la misma petición (`customer_invoice.php:355` antes que `:505`). En `sales_order_entry.php` no hay chequeo en `can_process`. Visto en el código; sin probar.
- S2. Factura con IVA incluido: el IVA no va a `ov_gst` y solo está en `trans_tax_details`. Factura 3: neto 27.23 + IVA 4.08 = 31.31, pero las líneas gravadas suman 31.32 (1 centavo de diferencia). (verificada en datos)
- S3. Numeración: el MAX excluye las facturas anuladas (`references.inc:183`), así que el último número anulado puede reutilizarse. (solo código)
- S4. Con `ref_no_auto_increase` activa, `write()` cambia la referencia sin avisar (`cart_class.inc:295-296`). (solo código)
- S5. El IVA de CHF usa el índice fijo '1' y redondeo a 1/20 (`cart_class.inc:524-529`). (solo código)
- S6. `sales_order_details.invoiced` nunca se actualiza en facturas normales; cualquier vista que lo use daría 0. (verificada en datos)
- S7. El texto del documento pasa por `html_entity_decode` con supresión de errores (`cart_class.inc:323-327`). (solo código)

Fuera de alcance: asientos contables (`sales_invoice_db.inc:136-186`), pago automático en contado (`:192-214`), prepago, flete, kits, moneda extranjera.
