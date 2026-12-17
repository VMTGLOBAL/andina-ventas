# Contrato del API · sistema nuevo

Es la única fuente de las rutas. Lo usan las specs (que solo nombran sus rutas), el subagente `migrador`, las pantallas de `src/Andina.Ventas.Web` (por `IApiVentas`) y el test de paridad (`tests/Andina.Ventas.Paridad`). Si cambia, cambia primero aquí.

Base: http://localhost:5280. Fuera de Development es https: por http el API responde 307 hacia https, antes de mirar `X-Api-Key` (CA-26 de `specs/acceso.md`).

## Reglas comunes
- Montos en JSON como números con 2 decimales. Fechas en `yyyy-MM-dd`.
- Códigos de cliente y producto iguales a los del legado (`debtor_no` y `stock_id`).
- `numero` siempre es texto: `PED-00004`, `COT-00003`, `001-001-000000005`. Quien lo recibe no lo interpreta; en una ruta va con `Uri.EscapeDataString`.
- `descuento` y `tarifaIva` son fracciones: `0.05` es 5 %, `0.15` es 15 %.
- Toda ruta `/api`, salvo `GET /api/salud`, pide el encabezado `X-Api-Key` con el valor de la configuración `Api:Clave`. Sin el encabezado, o con otro valor, responde 401 con `{ "error": "No autorizado" }` (CA-18 a CA-21 de `specs/acceso.md`).
- Errores, siempre con el cuerpo `{ "error": "mensaje" }`:

| Código | Cuándo |
|---|---|
| 400 | La petición está mal formada: falta un parámetro, el JSON no se puede leer o una cantidad está fuera de rango |
| 401 | Falta `X-Api-Key` o no es válida; en `POST /api/sesion`, también usuario o clave incorrectos |
| 404 | El documento, cliente o producto de la ruta no existe |
| 409 | Conflicto de estado: el pedido ya está facturado, o la `version` enviada es anterior |
| 422 | Regla de negocio: cliente bloqueado, producto inexistente en una línea, sin líneas, total 0 o menor, fechas |

- Un error no controlado es la excepción a ese cuerpo: fuera de Development responde 500 con `ProblemDetails` (`application/problem+json`), sin traza; en Development, la página de error detallada (CA-27 de `specs/base-comun.md`).

- Las listas leen solo `andina_nuevo`: los documentos del legado siguen en el legado.

## Base común
| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/salud` | 200 `{ "legado": "ok", "nuevo": "ok" }` o 503 con la base que falla |
| GET | `/api/clientes`, `/api/clientes/{codigo}` | Clientes leídos de `fa_legado`: `codigo`, `nombre`, `lista`, `descuento`, `exento`, `bloqueado` |
| GET | `/api/clientes/buscar?texto={texto}` | Los clientes cuyo `nombre` contiene `texto`, sin distinguir mayúsculas ni tildes, con la misma forma que `/api/clientes`; 400 si falta `texto` |
| GET | `/api/productos`, `/api/productos/{codigo}` | Productos leídos de `fa_legado`: `codigo`, `descripcion`, `tarifaIva` |
| GET | `/api/precios?producto={codigo}&lista={minorista\|mayorista}` | `{ "sinIva": 189.90, "iva": 28.49, "final": 218.39 }` |

En `/api/precios`, con una lista de IVA incluido (Minorista) `final` es el precio de la lista y `sinIva` es `final × 100 / 115`; con una lista sin IVA incluido (Mayorista) `sinIva` es el precio de la lista y `final` le suma el 15 %. Con un producto de tarifa 0 %, `iva` es 0 y `sinIva` es igual a `final`. Las fórmulas están en `specs/base-comun.md`.

Las listas de clientes y productos no traen los inactivos (ni los productos `no_sale` o activos fijos). `exento` es el de la sucursal por defecto del cliente.

## Frente acceso
| Método | Ruta | Entrada | Respuesta |
|---|---|---|---|
| POST | `/api/sesion` | `{ "usuario": "alumno", "clave": "..." }` | 200 `{ "usuario": "alumno", "nombre": "...", "rol": "Ventas (taller)", "menu": ["inicio", "clientes", "productos", "pedidos", "facturas"], "acciones": ["entregar", "facturar"] }`; 401 `{ "error": "..." }` si el usuario no existe, la clave no coincide o el usuario está inactivo |

`menu` trae, en orden, las opciones que el rol puede ver, y `acciones` los botones que puede usar. El API no guarda sesión: la guarda el front en una cookie (`specs/acceso.md`). El texto del error es el mismo en los tres casos de 401.

## Frente pedidos
`POST /api/pedidos`

```json
{ "cliente": "3", "lineas": [ { "producto": "ACE-001", "cantidad": 3 } ] }
```

Opcionales: `sucursal` (si no viene, la sucursal por defecto del cliente) y `fechaEntrega` (si no viene, la fecha del pedido más los días de entrega del legado). El precio y el descuento de cada línea son siempre los de la lista y el cliente: un `precio`, `descuento`, `subtotal`, `iva` o `total` que venga en el cuerpo se ignora.

201:

```json
{ "numero": "PED-00004", "estado": "Pendiente", "subtotal": 30.00, "iva": 4.50, "total": 34.50, "avisos": [] }
```

400 si a una línea le falta la cantidad, o la cantidad no es mayor que 0 o pasa de 1000: `{ "error": "La cantidad debe ser mayor que 0 y no pasar de 1000" }`.
422 si el cliente está bloqueado, un producto no existe, el total no es mayor que 0 o el precio de lista de un artículo de inventario es menor que 0: `{ "error": "El cliente está bloqueado" }`.
La lista de precios es la del cliente en el legado.

`POST /api/pedidos/calcular` recibe lo mismo que `POST /api/pedidos`, no guarda nada y responde 200:

```json
{ "lineas": [ { "producto": "ACE-001", "descripcion": "...", "unidad": "u", "cantidad": 3, "precio": 10.00, "descuento": 0.00, "importe": 30.00 } ], "subtotal": 30.00, "iva": 4.50, "total": 34.50 }
```

Esa forma de `lineas` es la misma en el detalle del pedido y de la factura.

Con los mismos datos da los mismos montos que `POST /api/pedidos`. Los errores son los mismos (400 y 422).

Consultas del mismo frente, para las pantallas:

| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/pedidos` | `[ { "numero": "PED-00004", "cliente": "3", "nombreCliente": "Ferretería & Pinturas", "fecha": "2026-12-12", "estado": "Pendiente", "total": 34.50 } ]`, del más nuevo al más viejo |
| GET | `/api/pedidos/{numero}` | Lo mismo, más `lineas` (`producto`, `descripcion`, `unidad`, `cantidad`, `precio`, `descuento`, `importe`), `subtotal`, `iva`, `ivaIncluido`, `sumaLineas`, `version` y `fechaEntrega` (`null` en un pedido guardado sin ella); 404 si no existe |

`estado` del pedido: `Pendiente`, `Entregado` o `Facturado`.

### Corte 2 (propuesta, todavía no se implementa)
| Método | Ruta | Entrada | Respuesta |
|---|---|---|---|
| POST | `/api/cotizaciones` | Igual que el pedido, con `validaHasta` | 201, igual que el pedido, con `numero` `COT-…` |
| POST | `/api/cotizaciones/{numero}/pedido` | `lineas[]` opcional, para editar cantidades | 201, el pedido creado |
| PUT | `/api/pedidos/{numero}`, `/api/cotizaciones/{numero}` | Igual que al crear, con `version` | 200 con la nueva `version`; 409 si la enviada es anterior |
| DELETE | `/api/pedidos/{numero}`, `/api/cotizaciones/{numero}` | | 204 |
| GET | `/api/cotizaciones`, `/api/cotizaciones/{numero}` | `todos` opcional en la lista | Como los pedidos |

## Frente entregas
`POST /api/pedidos/{numero}/entrega` entrega el pedido completo.

201: `{ "numero": "...", "pedido": "PED-00004", "estadoPedido": "Entregado" }`. 409 si el pedido ya está entregado o facturado; 404 si no existe; 422 si el cliente está bloqueado o ya no está activo.

## Frente facturas
`POST /api/pedidos/{numero}/factura` factura el pedido completo. Si el pedido no tiene entrega, la crea primero, como la factura directa del legado.

201:

```json
{ "numero": "001-001-000000005", "pedido": "PED-00004", "subtotal": 30.00, "iva": 4.50, "total": 34.50, "estadoPedido": "Facturado" }
```

409 si el pedido ya está facturado; 404 si no existe; 422 si el cliente está bloqueado o ya no está activo, o si el total no es mayor que 0.

| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/facturas` | `[ { "numero": "001-001-000000005", "pedido": "PED-00004", "nombreCliente": "...", "fecha": "2026-12-12", "total": 34.50 } ]`, de la más nueva a la más vieja |
| GET | `/api/facturas/{numero}` | Lo mismo, más `subtotal`, `iva`, `ivaIncluido`, `sumaLineas`, `estadoPedido` y `lineas` (como en el pedido); 404 si no existe |

En los dos detalles, `ivaIncluido` dice si los precios de las líneas ya traen el IVA y `sumaLineas` es la suma de los `importe` (reglas de dinero 7 a 9 de `specs/base-comun.md`). `subtotal` sigue siendo `total − iva`.

## Lo que compara el test de paridad
| Campo | Legado (después de una factura directa) | Sistema nuevo | Frente |
|---|---|---|---|
| subtotal, iva, total | `0_debtor_trans` tipo 10 y `0_trans_tax_details` | respuesta de `POST /api/pedidos` o de la factura; en pantallas, los `data-valor` del detalle de la factura | pedidos, facturas y pantallas |
| número de factura | `0_debtor_trans.reference` | `numero` de la factura | facturas y pantallas |
| estado del pedido | `0_sales_orders` y `0_sales_order_details` | `estadoPedido` | facturas y pantallas |
| tiempo | desde «Place Invoice» hasta la confirmación | las llamadas al API; en pantallas, desde `facturar` hasta ver el número | todos |
| pedido y factura impresos | PDF de `reporting/prn_redirect.php` (rep109 y rep107), leído con PdfPig | `/pedidos/{numero}/imprimir` y `/facturas/{numero}/imprimir` con `media print`, guardadas en PDF | pantallas |

Las páginas de impresión no necesitan endpoints nuevos: usan `GET /api/pedidos/{numero}` y `GET /api/facturas/{numero}`.
