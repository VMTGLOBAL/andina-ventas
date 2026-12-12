## Inventario: frente «pedidos» (cotización y pedido de venta), FrontAccounting 2.4.20

Alcance: se leyeron el punto de entrada, la capa de escritura, el carrito y el cálculo de impuestos. No se leyeron `sales_orders_view.php`, `sales_ui.inc:45` (check_edit_conflicts) ni `display_order_header`. Los nombres de columna salen del código, no se confirmaron en la base con MCP.

## Archivos
- `app/sales/sales_order_entry.php:20-50`: página única para cotización y pedido (y para entrega/factura directa). Define permisos por tipo.
- `app/sales/sales_order_entry.php:62-100`: `create_cart` según el GET (`NewOrder`, `NewQuotation`, `ModifyOrderNumber`, `ModifyQuotationNumber`, `NewQuoteToSalesOrder`).
- `app/sales/sales_order_entry.php:270-354`: `copy_to_cart` / `copy_from_cart`, pasan POST ↔ `$_SESSION['Items']`.
- `app/sales/sales_order_entry.php:365-474`: `can_process`, todas las validaciones previas a guardar.
- `app/sales/sales_order_entry.php:478-525`: guardado (`ProcessOrder`), `write(1)`, redirección `AddedID/UpdatedID/AddedQU/UpdatedQU`.
- `app/sales/sales_order_entry.php:529-613`: `check_item_data`, `handle_new_item`, `handle_update_item` (la línea se guarda aquí, precio y descuento de POST).
- `app/sales/sales_order_entry.php:617-655`: `handle_cancel_order` (borra, cierra o descarta).
- `app/sales/includes/cart_class.inc:94-107` constructor; `:133-169` `prepare_child` (cotización→pedido); `:288-347` `write` (despacha según tipo); `:398-420` `add/update_cart_item`; `:450-459` `get_items_total`; `:507-531` `get_taxes`; `:564-574` `get_trans_total`; `:703-732` `line_details`.
- `app/sales/includes/db/sales_order_db.inc:14-84` `add_sales_order`; `:88-106` `delete_sales_order`; `:111-118` `update_sales_order_version`; `:122-221` `update_sales_order`; `:225-279` `get_sales_order_header`; `:303-353` `read_sales_order`; `:357-384` `sales_order_has_deliveries`, `close_sales_order`; `:468-576` `get_sql_for_sales_orders_view`; `:625-642` `is_prepaid_order_open`.
- `app/sales/includes/sales_db.inc:172-196` `update_parent_line` (suma `qty_sent` en la línea de la cotización).
- `app/sales/includes/ui/sales_order_ui.inc:15-69` `add_to_order` (explota kits); `:72-100` `get_customer_details_to_order` (bloqueo de cliente).
- `app/taxes/tax_calc.inc:144-239` `get_tax_for_items`.
- `app/includes/types.inc:45-46` constantes (ST_SALESORDER=30, ST_SALESQUOTE=32); `:61-83` mapa padre-hijo (cotización→pedido→entrega→factura).
- `app/includes/data_checks.inc:646-660` `check_is_editable` (solo edita quien creó, salvo SA_EDITOTHERSTRANS).
- `app/includes/current_user.inc:299-303` `round2` (suma 1e-10 y redondea); `:448-453` `user_price_dec` (2 por defecto).

## Tablas
- `sales_orders` (escribe): INSERT en `sales_order_db.inc:24-43`; UPDATE en `:138-158` (incluye `version=version+1`, `total`, `prep_amount`, `payment_terms`); DELETE en `:95`. Columnas: order_no, type, debtor_no, trans_type (30/32), branch_code, customer_ref, reference, comments, ord_date, order_type, ship_via, deliver_to, delivery_address, contact_phone, freight_cost, from_stk_loc, delivery_date, payment_terms, total, prep_amount, version, alloc.
- `sales_order_details` (escribe): INSERT `:62-67` y `:186-195`; UPDATE `:197-207`; DELETE de líneas quitadas `:167-170`; `qty_sent` se suma en `sales_db.inc:183-184`; `sales_order_db.inc:71-72`. Columnas: id, order_no, trans_type, stk_code, description, unit_price, quantity, discount_percent, qty_sent, invoiced.
- Lee: `debtors_master` (nombre, moneda, descuento, condiciones, crédito), `cust_branch` (sucursal, grupo de impuestos, ubicación), `sales_types`, `tax_groups`, `locations`, `shippers`, `credit_status` (`dissallow_invoices`), `stock_master` (`get_item`, costo), `cust_allocations` y `debtor_trans` (pagos y prepagos vinculados), `voided`, `payment_terms` (`company_db.inc:123`).
- Escribe también: audit trail (`add_audit_trail`), `Refs->save` (referencias), `delete_attachments` al borrar, y reorder/email si `loc_notification` está activo.

## Reglas de negocio
- R1. Cotización y pedido comparten `sales_orders` y `sales_order_details`; se distinguen por `trans_type` 32/30 (`types.inc:45-46`, `sales_order_db.inc:24`).
- R2. Cliente, sucursal y fecha obligatorios (`sales_order_entry.php:371-389`).
- R3. Fecha fuera de año fiscal solo se valida para factura y entrega, no para pedido ni cotización (`:390`).
- R4. Mínimo una línea (`:395-399`).
- R5. Stock negativo bloquea guardar salvo `allow_negative_stock`. Aplica también a cotizaciones (`:400-404`).
- R6. Contado (`cash_sale`): exige caja del punto de venta y no pide datos de entrega (`:405-409`, `:449-456`).
- R7. Crédito: `deliver_to` de más de 1 carácter; dirección obligatoria salvo en cotización (`:412-422`).
- R8. Condición de prepago (`days_before_due=-1`): `prep_amount` > 0 y menor que el total (`:406-411`).
- R9. Fecha de entrega (o de validez, en cotización) no anterior a la fecha del documento (`:440-447`).
- R10. Referencia repetida: si `ref_no_auto_increase` renumera; si no, devuelve -1 (`cart_class.inc:293-301`, `sales_order_entry.php:489-499`).
- R11. Descuento 0-100 %, cantidad ≥ 0, y no bajar la cantidad de lo ya entregado (`:539-553`).
- R12. Precio bajo costo estándar solo avisa, no bloquea (`:555-570`).
- R13. Cotización→pedido: la línea copia `quantity - qty_done` (`cart_class.inc:151-152`); al guardar, suma eso a `qty_sent` de la cotización (`sales_order_db.inc:71-72`).
- R14. Un pedido con prepago y facturas o pagos no se modifica (`sales_order_entry.php:104-108`).
- R15. Concurrencia por `version` en el UPDATE (`sales_order_db.inc:153-158`).
- R16. Cancelar pedido: si ya tuvo entregas, se cierra (`quantity = qty_sent`); si no, se borra (`sales_order_entry.php:635-647`, `sales_order_db.inc:376-384`).
- R17. Cancelar cotización ya guardada la borra (`sales_order_entry.php:628-633`).
- R18. Cliente en espera (`dissallow_invoices`) muestra error en cabecera (`sales_order_ui.inc:82-83`).
- R19. Listado de cotizaciones oculta las vencidas o con `qty_sent>0`, salvo `show_all` (`sales_order_db.inc:541-542`).
- R20. Listado excluye documentos con valor 0 salvo `show_voided` (`:572-573`).
- R21. Permisos distintos para cotización (SA_SALESQUOTE) y pedido (SA_SALESORDER) (`sales_order_entry.php:31-50`).

## Cálculos de dinero
- Línea (base): `round(quantity * price * (1 - discount_percent), user_price_dec())` (`cart_class.inc:456-457`). El descuento se guarda como fracción: `Disc/100` (`sales_order_entry.php:608`).
- Subtotal: suma de las líneas anteriores (`cart_class.inc:450-459`).
- Base de impuesto por línea: `round(qty * price * (1 - discount_percent), dec)` (`cart_class.inc:516-518`). Usa `quantity` en pedido y `qty_dispatched` en cotización.
- Sin impuesto incluido: `Value = round2(price_base * rate / 100, dec)` por línea (`tax_calc.inc:190`). Flete: `round2(freight * rate / 100, dec)` (`tax_calc.inc:223`).
- Con impuesto incluido: `Value = round2(price_base * rate / (100 + multiplicador), dec)`, `Net = round2(price_base * 100 / (100 + multiplicador), dec)` (`tax_calc.inc:187-188`).
- Modo TCA_TOTALS: `Value = round2(Net * rate / 100, dec)` (`tax_calc.inc:231-236`).
- Total: `total = subtotal + freight_cost + Σ round(tax.Value, dec)`, solo si el impuesto no va incluido (`cart_class.inc:564-574`). Es lo que se guarda en `sales_orders.total` (`sales_order_db.inc:130`).
- Precio: el que escribe el usuario en el formulario (`sales_order_entry.php:607`). La lista de precios solo entra en los kits (`sales_order_ui.inc:19-25`).

## Sospechas (sin comprobar en ejecución salvo donde se indica)
- S1. CHF: el IVA del tipo con índice fijo `'1'` se redondea a 1/20 (`cart_class.inc:524-528`). Depende de la posición del tipo en el arreglo, no de su tipo.
- S2. El IVA se redondea por línea y luego se suma (`tax_calc.inc:187-190`), y el total vuelve a redondear (`cart_class.inc:571`). La regla nueva redondea al IVA del documento: puede haber diferencias de centavos.
- S3. `write()` aplica `html_entity_decode(ENT_QUOTES)` con `@` a referencia, comentarios, código y descripción (`cart_class.inc:323-328`). Puede cambiar textos y oculta errores.
- S4. En INSERT de `add_sales_order`, `price`, `quantity` y `discount_percent` van sin `db_escape` (`sales_order_db.inc:63-67`), mientras en UPDATE sí (`:189-195`). Hoy son floats de `input_num`, pero es inconsistente.
- S5. El control de `version` solo está en el WHERE. `db_query` solo falla por error SQL (`connect_db_mysqli.inc:67-73`) y no se mira el número de filas. Si no coincide, las líneas se actualizan igual (`sales_order_db.inc:153-158`, `:161-210`). A verificar.
- S6. Si no hay líneas, `NOT IN ()` daría error SQL (`:165-170`). Lo evita solo `can_process` (`sales_order_entry.php:395`).
- S7. En cotización→pedido, `qty_dispatched` se suma a la cotización, y `update_cart_item` lo iguala a la cantidad editada (`cart_class.inc:417`). Si el usuario cambia la cantidad, la cotización recibe la cantidad final, no el saldo. El comentario dice "clear all the quote" (`sales_order_db.inc:70-72`). Contradictorio, a verificar.
- S8. Borrar o cancelar un pedido creado desde cotización no revierte `qty_sent` de la cotización (`sales_order_db.inc:88-106`).
- S9. `delete_sales_order` no comprueba `cust_allocations`. El bloqueo de prepago solo se aplica al entrar a modificar (`sales_order_entry.php:104`, `:643`). A verificar.
- S10. Criterio de "pagado" distinto: el listado suma `prep_amount` de facturas (`sales_order_db.inc:503`), la cabecera suma `alloc` (`:248`).
- S11. El `OrderValue` del listado no incluye impuestos (`:472-474`), pero `sales_orders.total` sí. Trampa para la paridad de totales.
- S12. `get_sales_order_header` no devuelve nada si hay 0 filas o duplicados, solo muestra aviso (`:265-277`).
- S13. `NewQuoteToSalesOrder` no valida `is_numeric` (`sales_order_entry.php:97-99`), a diferencia del resto (`:62-89`). Va escapado al SQL.
- S14. Al crear pedido desde cotización, el comentario se reemplaza por "Sales Quotation # n" (`sales_order_entry.php:672`).
- S15. Mensaje en inglés sin traducir: "Invoice total amount cannot be less than zero." (`sales_order_entry.php:466`).
- S16. En `check_item_data`, el costo se divide por el tipo de cambio sin comprobar cero (`sales_order_entry.php:556`).
