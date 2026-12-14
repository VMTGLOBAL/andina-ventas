# Casos dorados · Comercial Andina

Documentos reales del legado que el sistema nuevo debe reproducir al centavo.
Se llenan en el bloque 6 con la consulta de abajo y se comparan con la pantalla del legado.

## Consulta (Claude la corre con el MCP `legado`; tú puedes pegarla en DBeaver o HeidiSQL)

```sql
SELECT t.reference AS factura, d.name AS cliente, t.tran_date AS fecha,
       t.tax_included AS precios_con_iva,
       ROUND(t.ov_amount, 2) AS monto,
       (SELECT ROUND(SUM(x.amount), 2) FROM 0_trans_tax_details x
         WHERE x.trans_type = 10 AND x.trans_no = t.trans_no) AS iva,
       ROUND(t.ov_amount + t.ov_gst + t.ov_freight + t.ov_freight_tax + t.ov_discount, 2) AS total
FROM 0_debtor_trans t
JOIN 0_debtors_master d ON d.debtor_no = t.debtor_no
WHERE t.type = 10
ORDER BY t.trans_no;
```

Líneas de una factura:

```sql
SELECT l.stock_id AS producto, l.quantity AS cantidad, l.unit_price AS precio,
       l.discount_percent AS descuento, l.unit_tax AS iva_unitario
FROM 0_debtor_trans_details l
WHERE l.debtor_trans_type = 10 AND l.debtor_trans_no = <numero>;
```

## Casos

| Código | Factura | Cliente (caso) | Monto | IVA | Total | Qué prueba |
|---|---|---|---|---|---|---|
| DOR-01 | 001-001-000000003 | María José Ñaupari (Minorista) | 67.32 | 4.08 | 67.32 | Lista Minorista con IVA incluido en el precio; mezcla una línea de tarifa 0 % con dos gravadas |
| DOR-02 | 001-001-000000002 | Distribuidora Los Andes S.A. (Mayorista) | 1278.46 | 191.77 | 1470.23 | Lista Mayorista, IVA aparte y 5 % de descuento en las tres líneas |
| DOR-03 | 001-001-000000004 | Fundación Manos Unidas (exento) | 275.89 | 0.00 | 275.89 | Cliente con grupo «IVA 0% (exento)»: el IVA sale 0, pero el legado cobra el precio con el IVA incluido (lista Minorista) |
| DOR-04 | 001-001-000000001 | Ferretería El Tornillo Feliz Cía. Ltda. (IVA por línea) | 2180.76 | 327.11 | 2507.87 | El IVA redondeado por línea suma 327.12 (263.93 + 58.97 + 4.22) y el del documento es 327.11 (lista Mayorista) |

## Precios y clientes en la base
Leídos de `fa_legado` el 2026-12-14, para escribir pruebas sin consultar la base. Solo lo activo. Los textos van decodificados.

Todos los precios son de la lista Minorista (USD, con IVA incluido). La lista Mayorista no tiene precios propios: es el precio Minorista × 0.9, a 2 decimales, y suma el IVA aparte.

| `stock_id` | Descripción | Unidad | Precio Minorista | Mayorista (derivado) | IVA | Tipo (`mb_flag`) | Costo estándar |
|---|---|---|---|---|---|---|---|
| `CAB-HDMI` | Cable HDMI 2 m | und | 7.82 | 7.04 | 15 % | Inventario (B) | 2.40 |
| `IMP-LAS` | Impresora láser monocromática | und | 281.75 | 253.58 | 15 % | Inventario (B) | 170.00 |
| `LAP-14` | Laptop 14" Core i5 16GB | und | 977.50 | 879.75 | 15 % | Inventario (B) | 620.00 |
| `LIB-CONT` | Libro: Contabilidad básica | und | 18.00 | 16.20 | 0 % | Inventario (B) | 11.00 |
| `MON-24` | Monitor 24" IPS | und | 218.39 | 196.55 | 15 % | Inventario (B) | 120.00 |
| `MOU-INAL` | Mouse inalámbrico | und | 14.94 | 13.45 | 15 % | Inventario (B) | 5.50 |
| `PAP-A4` | Papel bond A4 75 g | resma | 5.46 | 4.91 | 15 % | Inventario (B) | 3.10 |
| `SRV-INST` | Servicio de instalación | hr | 28.75 | 25.88 | 15 % | Servicio (D) | 0.00 |
| `TEC-USB` | Teclado USB en español | und | 16.68 | 15.01 | 15 % | Inventario (B) | 7.00 |
| `TON-85A` | Tóner compatible 85A | und | 45.89 | 41.30 | 15 % | Inventario (B) | 18.00 |

| `debtor_no` | Cliente | Lista | Descuento | Grupo de impuesto |
|---|---|---|---|---|
| 1 | Ferretería El Tornillo Feliz Cía. Ltda. | Mayorista | 0 % | IVA 15% |
| 2 | Distribuidora Los Andes S.A. | Mayorista | 5 % | IVA 15% |
| 3 | Hotel Mirador del Pacífico | Minorista | 0 % | IVA 15% |
| 4 | Fundación Manos Unidas | Minorista | 0 % | IVA 0% (exento) |
| 5 | Consultora Pérez & Asociados | Minorista | 0 % | IVA 15% |
| 6 | Panadería La Espiga Dorada | Minorista | 0 % | IVA 15% |
| 7 | Constructora Volcán Alto S.A. | Mayorista | 0 % | IVA 15% |
| 8 | María José Ñaupari | Minorista | 0 % | IVA 15% |

Preferencias que afectan a la venta: `default_delivery_required` = 1, `allow_negative_prices` = 1, `allow_negative_stock` = 0.

## Escenarios de paridad

Cada caso dorado se copia como escenario en `tests/Andina.Ventas.Paridad/escenarios.json`: el cliente (`debtor_no`) y las líneas (`stock_id`, cantidad) de la factura.
Cuando la tabla Decisiones de la spec dice «corregir», el escenario lleva en `aceptadas` el valor correcto que debe dar el sistema nuevo; el legado mostrará su valor con el error y el test lo marca como diferencia aceptada.

Clientes con su lista y grupo de impuesto, para elegir los escenarios:

```sql
SELECT d.debtor_no, d.name, d.credit_status, s.sales_type AS lista, s.tax_included AS con_iva, g.name AS grupo_impuesto
FROM 0_debtors_master d
JOIN 0_cust_branch b ON b.debtor_no = d.debtor_no
JOIN 0_sales_types s ON s.id = d.sales_type
JOIN 0_tax_groups g ON g.id = b.tax_group_id
ORDER BY d.debtor_no;
```

## Impresión

Cada factura dorada también se imprime. En el legado, abre la factura y usa «Print Sales Invoice» (o «Print This Order» en su pedido): sale el PDF de `reporting/rep107.php` (factura) o `reporting/rep109.php` (pedido). Anota qué lleva, porque es lo que tiene que llevar la impresión del sistema nuevo:

| Dato | Dónde sale en el PDF del legado | Fuente en la base |
|---|---|---|
| Número | Encabezado | `0_debtor_trans.reference` (factura) |
| Fecha | Encabezado | `0_debtor_trans.tran_date` |
| Cliente | Bloque del destinatario | `0_debtors_master.name` |
| Líneas: código, descripción, cantidad, unidad, precio, descuento, importe | Una fila por producto | `0_debtor_trans_details` o `0_sales_order_details`; la unidad, `0_stock_master.units` |
| Subtotal, IVA y total | Al pie | `ov_amount`, `0_trans_tax_details`, total |

`/paridad pantallas` imprime los dos documentos de cada escenario en los dos sistemas y guarda los PDF en `paridad-resultados/impresion/` para que los compares a ojo.