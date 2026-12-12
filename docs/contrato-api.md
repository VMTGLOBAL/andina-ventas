# Contrato del API · sistema nuevo

Lo usan las specs, el subagente `migrador`, las pantallas de `src/Andina.Ventas.Web` (por `IApiVentas`) y el test de paridad (`tests/Andina.Ventas.Paridad`). Si cambia, cambia primero aquí.

Base: http://localhost:5280. Montos en JSON como números con 2 decimales. Códigos de cliente y producto iguales a los del legado (`debtor_no` y `stock_id`).

## Base común
| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/salud` | 200 `{ "legado": "ok", "nuevo": "ok" }` o 503 con la base que falla |
| GET | `/api/clientes`, `/api/clientes/{codigo}` | Clientes leídos de `fa_legado` |
| GET | `/api/productos`, `/api/productos/{codigo}` | Productos leídos de `fa_legado` |
| GET | `/api/precios?producto={codigo}&lista={minorista\|mayorista}` | `{ "sinIva": 10.00, "iva": 1.50, "final": 11.50 }` |

## Frente pedidos
`POST /api/pedidos`

```json
{ "cliente": "3", "lineas": [ { "producto": "ACE-001", "cantidad": 3 } ] }
```

201:

```json
{ "numero": "26", "estado": "Pendiente", "subtotal": 30.00, "iva": 4.50, "total": 34.50 }
```

422 si el cliente está bloqueado o un producto no existe: `{ "error": "El cliente está bloqueado" }`.
La lista de precios es la del cliente en el legado.

Consultas del mismo frente, para las pantallas:

| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/pedidos` | `[ { "numero": "26", "cliente": "3", "nombreCliente": "Ferretería & Pinturas", "fecha": "2026-12-12", "estado": "Pendiente", "total": 34.50 } ]`, del más nuevo al más viejo |
| GET | `/api/pedidos/{numero}` | Lo mismo, más `lineas` (`producto`, `descripcion`, `cantidad`, `precioSinIva`, `totalLinea`), `subtotal` e `iva`; 404 si no existe |

## Frente facturas
`POST /api/pedidos/{numero}/factura` factura el pedido completo.

201:

```json
{ "numero": "001-001-000000005", "pedido": "26", "subtotal": 30.00, "iva": 4.50, "total": 34.50, "estadoPedido": "Facturado" }
```

409 si el pedido ya está facturado.

| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/facturas` | `[ { "numero": "001-001-000000005", "pedido": "26", "nombreCliente": "...", "fecha": "2026-12-12", "total": 34.50 } ]`, de la más nueva a la más vieja |
| GET | `/api/facturas/{numero}` | Lo mismo, más `subtotal`, `iva`, `estadoPedido` y `lineas`; 404 si no existe |

Las fechas van en `yyyy-MM-dd`. Las listas leen solo `andina_nuevo`: los documentos del legado siguen en el legado.

## Frente entregas (si se hace)
`POST /api/pedidos/{numero}/entrega` → 201 `{ "numero": "...", "pedido": "26", "estadoPedido": "Entregado" }`.

## Lo que compara el test de paridad
| Campo | Legado (después de una factura directa) | Sistema nuevo | Frente |
|---|---|---|---|
| subtotal, iva, total | `0_debtor_trans` tipo 10 y `0_trans_tax_details` | respuesta de `POST /api/pedidos` o de la factura; en pantallas, los `data-valor` del detalle de la factura | pedidos, facturas y pantallas |
| número de factura | `0_debtor_trans.reference` | `numero` de la factura | facturas y pantallas |
| estado del pedido | `0_sales_orders` y `0_sales_order_details` | `estadoPedido` | facturas y pantallas |
| tiempo | desde «Place Invoice» hasta la confirmación | las llamadas al API; en pantallas, desde `facturar` hasta ver el número | todos |
| pedido y factura impresos | PDF de `reporting/prn_redirect.php` (rep109 y rep107), leído con PdfPig | `/pedidos/{numero}/imprimir` y `/facturas/{numero}/imprimir` con `media print`, guardadas en PDF | pantallas |

Las páginas de impresión no necesitan endpoints nuevos: usan `GET /api/pedidos/{numero}` y `GET /api/facturas/{numero}`.