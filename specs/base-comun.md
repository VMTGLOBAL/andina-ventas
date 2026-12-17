# Spec · Base común

Estado: Aprobada
Fuente: notas del recorte del legado, datos de Comercial Andina en `fa_legado`, `docs/contrato-api.md` y los inventarios de `docs/inventario/`
Revisión del 2026-12-12: los errores de dinero del legado pasan de «corregir» a **replicar** (decisión de la usuaria). Cambian CA-04, CA-05 y CA-06, se agregan CA-14 a CA-16 y la sección «Reglas de dinero». El código y las pruebas de la primera versión (`CalculadoraIva`, `ListaPrecios`) se ajustan en el paso 1 del carril API de `/migrar-todo`.
Revisión del 2026-12-14: se agregan CA-17 a CA-26, la columna «Corte» y las reglas de dinero 8 y 9; la regla 1 recoge el precio propio de la lista.

## Qué hace hoy el legado
Clientes, productos, listas de precios, IVA y numeración viven en tablas maestras (`0_debtors_master`, `0_cust_branch`, `0_stock_master`, `0_prices`, `0_sales_types`, `0_tax_types`, `0_tax_groups`, `0_reflines`) y se leen desde cada página de ventas. Las reglas de precio e impuesto están en `app/sales/includes/sales_db.inc:73-134`, `app/sales/includes/cart_class.inc:450-531` y `app/taxes/tax_calc.inc:144-238`. El IVA se calcula con `tax_algorithm` = 1 (`TCA_TOTALS`): sobre la suma de netos, no por línea.

## Alcance
- Entra: solución .NET de 4 proyectos, entidades Cliente (con sus sucursales), Producto y ListaPrecios, calculadora de IVA, numeración de documentos, `Resultado<T>` y su traducción a HTTP, lectura directa de las tablas maestras de `fa_legado` con el usuario `andina_app` (sin copiar datos), esquema propio `andina_nuevo` con su migración inicial, `GET /api/salud`.
- Queda fuera: cobros y reportes PDF. Usuarios y claves van en `specs/acceso.md`. Del proyecto Web solo se crea el esqueleto Blazor en http://localhost:5290 con `Api:Url` en `appsettings.json`; las pantallas son del frente `pantallas`.

## Reglas de dinero
Valen para todos los frentes (pedidos, entregas, facturas). Replican al legado. Todo en `decimal`; todos los redondeos a 2 decimales con `AwayFromZero`.

1. **Precio de lista**: si el producto tiene en `0_prices` un precio para la lista del cliente, es ese, sin factor. Si no, el precio base (el de la lista Minorista, que ya trae el IVA) × factor de la lista del cliente. En los dos casos, a 2 decimales y sin quitarle el IVA.
2. **Total de línea** (`importe`): `cantidad × precio × (1 − descuento)`, a 2 decimales. El descuento es una fracción (0.05 es 5 %).
3. **Lista sin IVA incluido** (Mayorista): IVA = 15 % de la suma de los totales de las líneas gravadas, a 2 decimales. Total = suma de líneas + IVA.
4. **Lista con IVA incluido** (Minorista): el neto de cada línea gravada es `total de línea × 100 / 115`, a 2 decimales; IVA = 15 % de la suma de netos, a 2 decimales. Total = suma de líneas.
5. **Cliente exento**: IVA 0.00 y el mismo precio que los demás clientes de su lista. La exención es la del grupo de impuesto de la sucursal del documento.
6. **Producto de tarifa 0 %**: su línea no entra en la base del IVA.
7. `subtotal = total − IVA`.
8. *Eliminada el 2026-12-16*: el precio no se puede indicar desde fuera, sale siempre de la lista del cliente (CA-42 de `specs/pedidos.md`).
9. **Montos por línea**: un documento guarda y muestra `precio`, `descuento` e `importe` en los términos de su lista. No existe un precio sin IVA por línea. La suma de los importes (`sumaLineas`) es el «Sub-total» que imprime el legado y no siempre es el `subtotal` de la regla 7.

## Criterios de aceptación
| Código | Dado | Cuando | Entonces | Corte |
|---|---|---|---|---|
| CA-01 | La solución recién clonada | `dotnet build Andina.Ventas.slnx` | Compila sin errores ni advertencias nuevas | 1 |
| CA-02 | Lista sin IVA incluido, un producto de tarifa 15 % a 10,00 | Se calculan 3 unidades | Subtotal 30,00, IVA 4,50 y total 34,50 | 1 |
| CA-03 | Un producto con tarifa 0 % | Se calcula el IVA | IVA 0,00 | 1 |
| CA-04 | Un cliente exento de lista Minorista | Se agrega `MON-24` | Precio 218,39 (el de su lista, con el IVA dentro) e IVA 0,00 | 1 |
| CA-05 | Lista Minorista (IVA incluido) | Se pide el precio de `MON-24` | 218,39; el neto de una línea de 218,39 es 189,90 (× 100 / 115) | 1 |
| CA-06 | Lista Mayorista (factor 0,9, sin IVA incluido) | Se pide el precio de `LAP-14` (977,50 en Minorista) y de `MON-24` | 879,75 y 196,55 (218,39 × 0,9 a 2 decimales); el IVA se suma aparte | 1 |
| CA-07 | La última factura es `001-001-000000004` | Se pide el siguiente número de factura | `001-001-000000005` | 1 |
| CA-08 | Un cliente bloqueado por mora | Se intenta crear un documento para él | `Resultado` en falla con el mensaje «El cliente está bloqueado» | 1 |
| CA-09 | La base compartida preparada con `db/base-compartida.sql` | Se pide `GET /api/clientes` y `GET /api/productos` | Devuelven los 8 clientes y 10 productos leídos de `fa_legado`, sin copiarlos a `andina_nuevo` | 1 |
| CA-10 | Un nombre de cliente guardado como `Ferretería &amp; Pinturas` en el legado | Se lee | Se devuelve como `Ferretería & Pinturas` | 1 |
| CA-11 | `Legado:Prefijo` vale `0_` | Se arma el modelo de `LegadoContext` | Las entidades apuntan a `0_debtors_master`, `0_stock_master`, `0_prices`; con otro prefijo, a las tablas con ese prefijo | 1 |
| CA-12 | Una entidad del legado modificada en `LegadoContext` | Se llama a `SaveChanges` | Falla con «El legado es de solo lectura» y no se envía nada a la base | 1 |
| CA-13 | La API arrancada | Se pide `GET /api/salud` | Responde 200 con `{ "legado": "ok", "nuevo": "ok" }`, o 503 diciendo cuál base no responde | 1 |
| CA-14 | Líneas con IVA incluido de DOR-01 (cliente 8: `LIB-CONT` 2, `PAP-A4` 3, `MOU-INAL` 1) | Se calculan los totales | Subtotal 63,24, IVA 4,08 (15 % de la suma de netos 27,23) y total 67,32 | 1 |
| CA-15 | Líneas sin IVA incluido de DOR-04 (cliente 1: `LAP-14` 2, `MON-24` 2, `CAB-HDMI` 4) | Se calculan los totales | Subtotal 2180,76, IVA 327,11 (sobre la suma; por línea daría 327,12) y total 2507,87 | 1 |
| CA-16 | `GET /api/precios` de `MON-24` | Se pide con `lista=minorista` y con `lista=mayorista` | Minorista: `final` 218,39, `sinIva` 189,90, `iva` 28,49. Mayorista: `sinIva` 196,55, `iva` 29,48, `final` 226,03 | 1 |
| CA-17 | Líneas con descuento de DOR-02 (cliente 2, 5 %: `TON-85A` 20, `PAP-A4` 60, `TEC-USB` 15), lista sin IVA incluido | Se calculan los totales | Subtotal 1278,46, IVA 191,77 y total 1470,23 | 1 |
| CA-18 | Una línea de cantidad 1, precio 10,25 y descuento 0.5 | Se calcula su total | 5,13 (el medio centavo sube) | 1 |
| CA-19 | Lista con IVA incluido y diez líneas gravadas de 0,10 | Se calculan los totales | IVA 0,14 (cada neto es 0,09), subtotal 0,86 y total 1,00 | 1 |
| CA-20 | Un producto de precio base 100,00 con precio propio 80,00 para la lista Mayorista | Se pide su precio en esa lista | 80,00, sin aplicar el factor | 1 |
| CA-21 | Un producto de tarifa 0 % (`LIB-CONT`) | Se pide `GET /api/precios` con cualquiera de las dos listas | `iva` 0,00 y `sinIva` igual a `final` | 1 |
| CA-22 | Un cliente con varias sucursales activas | No se indica la sucursal | Se usa la primera por `branch_ref`; `exento` del cliente es el de esa sucursal | 1 |
| CA-23 | Un cliente con dos sucursales de grupos de impuesto distintos, uno exento | Se calcula un documento para cada sucursal | Solo el de la sucursal exenta lleva IVA 0,00 | 1 |
| CA-24 | Un cliente, una sucursal o un producto inactivo, o un producto `no_sale` o activo fijo | Se listan, o un documento lo usa | No aparece en las listas y el documento se rechaza como si no existiera | 1 |
| CA-25 | Los últimos del legado son `PED-00003`, `COT-00002` y `NE-000002`, y no hay ninguno en el sistema nuevo | Se pide el siguiente número de cada tipo | `PED-00004`, `COT-00003` y `NE-000003` | 1 |
| CA-26 | Un `Resultado` en falla por dato inexistente en la ruta, conflicto de estado o regla de negocio | El API responde | 404, 409 o 422 respectivamente, con `{ "error": "mensaje" }`; una petición mal formada responde 400 | 1 |
| CA-27 | Una excepción que nadie controla | El API responde | En Development, la página de error detallada. Fuera de Development, 500 con `ProblemDetails` (`application/problem+json`), sin el mensaje de la excepción, su tipo ni la traza | 1 |

### Pasadas del `migrador`
| Pasada | Criterios |
|---|---|
| 1 · Dinero | CA-02 a CA-06 y CA-14 a CA-20 |
| 2 · Datos y API | CA-09 a CA-13 y CA-21 a CA-24 |
| 3 · Solución, numeración y errores | CA-01, CA-07, CA-08, CA-25 y CA-26 |

## Casos dorados
CA-14, CA-15 y CA-17 usan las líneas de DOR-01, DOR-04 y DOR-02. Los cuatro casos completos los reproducen los frentes de pedidos y facturas.

## Decisiones
| Comportamiento del legado | Evidencia | Decisión | Por qué |
|---|---|---|---|
| El factor de la lista Mayorista se aplica sobre el precio con IVA y luego se vuelve a sumar IVA (doble IVA) | `0_prices` solo tiene Minorista; `LAP-14` 977,50 × 0,9 = 879,75 en `PED-00001` | Replicar (CA-06) | Paridad al centavo en esta etapa; va en «Correcciones pendientes» |
| El cliente exento paga el precio con IVA incluido | `MON-24` a 218,39 en la factura `001-001-000000004` | Replicar (CA-04) | Igual |
| Con IVA incluido, neto + IVA no suma el total (27,23 + 4,08 = 31,31 frente a 31,32) | `0_trans_tax_details` de la factura `001-001-000000003`; `docs/inventario/facturas.md` S2 | Replicar (CA-14) | Igual |
| El IVA se redondea sobre la suma de netos, no por línea | `tax_algorithm` = 1; factura 1 = 327,11; `docs/inventario/facturas.md` | Replicar (CA-15) | Es lo que muestran los datos; el primer inventario decía lo contrario |
| El precio derivado de la lista se usa a 2 decimales | Precios guardados en `0_sales_order_details` | Replicar (CA-06) | Igual |
| El precio propio de la lista gana sobre el factor | `app/sales/includes/sales_db.inc:104-111` | Replicar (CA-20) | Igual |
| La sucursal por defecto es la primera por `branch_ref` entre las activas | `app/includes/ui/ui_lists.inc:632-654` | Replicar (CA-22) | Igual |
| Las listas de la venta ocultan clientes y productos inactivos, los `no_sale` y los activos fijos | `app/includes/ui/ui_lists.inc:575-606`, `:899-921` | Replicar (CA-24) | Igual |
| Sin precio en la lista ni en la base, el legado propone 0 | `app/sales/includes/sales_db.inc:128-129` | Replicar en los documentos; `GET /api/precios` responde 404 | Sin criterio: no ocurre en los datos |
| El cliente en espera no puede colocar un pedido | `app/sales/sales_order_entry.php:754-786` | Replicar (CA-08) | Igual |
| Textos guardados con entidades HTML | Inventario del explorador | Corregir al leer (CA-10) | El texto plano se codifica solo al mostrar; no afecta a la paridad de montos |
| El sistema nuevo y el legado comparten la base | `db/base-compartida.sql` | Leer maestros de `fa_legado` y escribir solo en `andina_nuevo` | No hay que migrar datos todavía y el legado sigue siendo el dueño de sus tablas |
| La numeración sigue la del legado | `0_debtor_trans`, `0_refs` y `0_reflines` | El siguiente número sale del mayor entre el último del legado y el último de `andina_nuevo` | Mientras convivan, el sistema nuevo no repite un número del legado |
| Claves en MD5 sin sal | `0_users.password` | Ver `specs/acceso.md` | El login valida contra los usuarios del legado |

## Verificado en los datos (2026-12-14)
| Preferencia o dato del legado | Valor | Efecto |
|---|---|---|
| `round_to` | 1 | El precio de lista se redondea a 2 decimales (regla 1) |
| `add_pct` | -1 | No se calculan precios desde el costo |
| Precios en `0_prices` | Los 10 productos, solo en la lista Minorista | Ningún producto está sin precio ni tiene precio propio en Mayorista |
| Clientes y sucursales | 8 clientes con una sucursal cada uno, todos activos | CA-09 se mantiene |
| Productos | 10, activos y vendibles; unidades `und`, `resma` y `hr` | CA-09 se mantiene |

Los casos de CA-20, CA-22, CA-23 y CA-24 no existen en los datos: sus pruebas usan dobles.

## Correcciones pendientes
Fallos que hoy se replican y se corregirán cuando se decida. Hasta que cambie su fila en «Decisiones», el código los replica.

| Fallo | Efecto |
|---|---|
| Doble IVA en Mayorista | Se cobra de más al cliente |
| El exento paga el precio con IVA incluido | Se cobra de más al cliente |
| Neto + IVA no suma el total con IVA incluido | Descuadre de 1 centavo |

## Contrato
Rutas de este frente, definidas en `docs/contrato-api.md`: `GET /api/salud`, `GET /api/clientes`, `GET /api/clientes/{codigo}`, `GET /api/productos`, `GET /api/productos/{codigo}`, `GET /api/precios`.

## Datos
- `appsettings.json` trae las cadenas de XAMPP (`ConnectionStrings:Legado` y `ConnectionStrings:Nuevo`, puerto 3306) sin la clave de `andina_app`. La cadena completa se define en user-secrets o con variables de entorno, como dice `CLAUDE.md`. Con Docker cambia solo el puerto, 3307; las bases se llaman igual.
- `LegadoContext` mapea solo las columnas que usa el sistema nuevo. Las pruebas de `tests/Andina.Ventas.Pruebas` no se conectan a la base.
