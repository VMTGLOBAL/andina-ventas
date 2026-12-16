# Spec · Pantallas

Estado: Aprobada
Fuente: menú de ventas del legado (`app/sales/`), `docs/contrato-api.md` y el design system de `src/Andina.Ventas.Web/CLAUDE.md`
Revisión del 2026-12-12: se agregan la pantalla `/entrar`, `salir` y `usuario-actual` (sus criterios están en `specs/acceso.md`), el botón `entregar` (CA-P18) y el estado «Entregado»; CA-P17 ya tiene su ruta en el contrato.
Revisión del 2026-12-14: la impresión replica al legado (CA-P14 y CA-P15): precio guardado, descuento, unidad y subtotal como suma de las líneas.
Segunda revisión del 2026-12-14: el detalle del pedido muestra la fecha de entrega (CA-P19).
Revisión del 2026-12-16: el aspecto pasa a seguir los frames de Figma (ver «Diseño elegido»). No cambian criterios, rutas ni `data-prueba`.

## Qué hace hoy el legado
El vendedor entra a un menú con unas 40 opciones de ventas, reportes y configuración. Para facturar usa «Direct Invoice», que crea el pedido, la entrega y la factura en una sola pantalla que se recarga por AJAX cada vez que cambia una lista. Los montos salen con el formato de la configuración de la empresa. Para imprimir, los enlaces «Print This Order» y «Print Sales Invoice» llaman a `reporting/prn_redirect.php`, que arma un PDF con TCPDF (`reporting/rep109.php` para el pedido y `reporting/rep107.php` para la factura): datos de la empresa, número, fecha, cliente, una fila por producto con código, descripción, cantidad, precio e importe, y al pie subtotal, IVA y total.

## Alcance
- Entra: página principal y las pantallas de Clientes, Productos, Pedidos (lista, nuevo, detalle e impresión) y Facturas (lista, detalle e impresión), en `src/Andina.Ventas.Web`, sobre el API de `docs/contrato-api.md`.
- Entra también: la pantalla de entrada y el menú según el rol, con los criterios de `specs/acceso.md`, y entregar un pedido desde su detalle.
- Queda fuera: lista y detalle de entregas, cobros, reportes, administración de usuarios y configuración.
- Este frente se migra en paralelo con pedidos y facturas: programa contra el contrato con un doble de `IApiVentas`. Las rutas reales llegan al unirse con esos frentes.

## Pantallas y atributos de prueba
Los `data-prueba` son el contrato con `tests/Andina.Ventas.Paridad`. Los montos llevan además `data-valor` con el valor invariante (`34.50`).

| Ruta | Pantalla | `data-prueba` |
|---|---|---|
| `/entrar` | Entrar (renderizado estático, sin `lista`) | `usuario`, `clave`, `entrar`, `error` |
| todas menos `/entrar` y las de impresión | Menú y barra | `menu-inicio`, `menu-clientes`, `menu-productos`, `menu-pedidos`, `menu-facturas` (solo las opciones que el rol permite), `usuario-actual`, `salir`, `lista` |
| `/` | Inicio | `indicador-pedidos-pendientes`, `indicador-facturado-hoy`, `ultima-factura` |
| `/clientes` | Clientes | `buscar`, `tabla-clientes` |
| `/productos` | Productos | `tabla-productos` |
| `/pedidos` | Pedidos | `tabla-pedidos`, `nuevo-pedido` |
| `/pedidos/nuevo` | Nuevo pedido | `cliente`, `producto`, `cantidad`, `agregar-linea`, `lineas`, `guardar-pedido`, `error` |
| `/pedidos/{numero}` | Detalle del pedido | `numero-pedido`, `estado-pedido`, `subtotal`, `iva`, `total`, `entregar`, `facturar`, `imprimir`, `error` |
| `/facturas` | Facturas | `tabla-facturas` |
| `/facturas/{numero}` | Detalle de la factura | `numero-factura`, `estado-pedido`, `subtotal`, `iva`, `total`, `imprimir` |
| `/pedidos/{numero}/imprimir` y `/facturas/{numero}/imprimir` | Documento para imprimir | `documento`, `doc-numero`, `doc-fecha`, `doc-cliente`, `doc-linea` (una por producto, con `data-codigo` y `data-cantidad`), `doc-subtotal`, `doc-iva`, `doc-total` |

`imprimir` es un enlace a la página de impresión. Los montos del documento llevan `data-valor`, igual que en el detalle.

`cliente` y `producto` son `<select>` cuyo `value` es el código del legado (`debtor_no`, `stock_id`).

## Criterios de aceptación
| Código | Dado | Cuando | Entonces |
|---|---|---|---|
| CA-P01 | Cualquier pantalla con menú, con un rol que ve las cinco opciones | Se renderiza | Muestra «Comercial Andina», el menú con las cinco opciones y la actual con `aria-current="page"` |
| CA-P02 | 3 pedidos Pendiente y 2 facturas de hoy por 34,50 y 10,00 | Se abre Inicio | Pedidos pendientes 3, facturado hoy `$ 44,50` y la última factura con su número |
| CA-P03 | Los 8 clientes del API | Se escribe «ferre» en `buscar` | La tabla muestra solo los que tienen «ferre» en el nombre o el código, sin llamar otra vez al API; los exentos y bloqueados llevan su insignia |
| CA-P04 | Los 10 productos del API | Se abre Productos | Cada fila muestra código, descripción, precio final de la lista Minorista y la tarifa de IVA (15 % o 0 %) |
| CA-P05 | Pedidos de varias fechas | Se abre Pedidos | Se listan del más nuevo al más viejo, con número, cliente, fecha, insignia de estado y total; sin pedidos, el estado vacío con el enlace `nuevo-pedido` |
| CA-P06 | Un cliente bloqueado | Se abre Nuevo pedido | Aparece en `cliente` deshabilitado y con la insignia Bloqueado |
| CA-P07 | Cliente y producto elegidos | Se agrega una línea con cantidad 0 | No se agrega y el campo cantidad muestra «La cantidad debe ser mayor que cero» |
| CA-P08 | Un pedido con líneas | Se pulsa `guardar-pedido` | Se llama a `POST /api/pedidos` y se navega a `/pedidos/{numero}`; con 422 se queda en la pantalla y muestra el mensaje del API en `error` |
| CA-P09 | Un pedido Pendiente o Entregado | Se abre su detalle | Muestra subtotal, IVA y total con `data-valor`, y el botón `facturar`; con el pedido Facturado el botón no aparece |
| CA-P10 | Un pedido Pendiente | Se pulsa `facturar` | Se llama a `POST /api/pedidos/{numero}/factura` y se navega a `/facturas/{numero}` con el número y el estado Facturado; con 409 muestra «El pedido ya está facturado» en `error` |
| CA-P11 | Un monto de 1234,5 | Se muestra con `Monto` | Se ve `$ 1.234,50` y `data-valor="1234.50"` |
| CA-P12 | Cualquier formulario | Se renderiza | Cada control tiene su `<label>` y cada botón tiene texto |
| CA-P13 | Una pantalla recién cargada | El circuito de Blazor queda interactivo | Aparece `data-prueba="lista"`; antes no. Se prueba en la paridad con Playwright |
| CA-P14 | Una factura emitida | Se pulsa `imprimir` en su detalle | Se abre `/facturas/{numero}/imprimir` con «Comercial Andina», número, fecha, cliente, una fila por producto (código, descripción, cantidad, unidad, precio, descuento e importe) y al pie subtotal, IVA y total, con los valores del PDF de `rep107.php`: `precio` e `importe` en los términos de la lista y subtotal = `sumaLineas`. El descuento sale como «5,00 %» y vacío si es 0. Con `ivaIncluido`, la etiqueta del impuesto es «IVA 15 % incluido». En DOR-01: subtotal 67,32, IVA 4,08 y total 67,32 |
| CA-P15 | Un pedido guardado | Se pulsa `imprimir` en su detalle | Se abre `/pedidos/{numero}/imprimir` con los mismos datos y reglas, titulado «Pedido»; los que trae el PDF de `rep109.php` |
| CA-P16 | Un documento para imprimir | Se imprime (`@media print`) | Sale en una hoja A4, negro sobre blanco, sin menú ni barra superior ni botones; la página se abre y se imprime sin depender del circuito interactivo |

## Casos dorados
Los mismos escenarios de `tests/Andina.Ventas.Paridad/escenarios.json`, ahora hechos por la pantalla: `/paridad pantallas` crea el pedido y lo factura en el navegador, y compara subtotal, IVA, total, número de factura, estado y tiempo con el legado. Después imprime el pedido y la factura en los dos sistemas: guarda los PDF en `paridad-resultados/impresion/` y revisa que el del legado y el del nuevo lleven cliente, productos y total, y la factura su número.

`doc-subtotal` es `sumaLineas`, no el `subtotal` del detalle: con IVA incluido (DOR-01) son distintos. `tests/Andina.Ventas.Paridad/NuevoWeb.cs` espera en `doc-subtotal` el total cuando `ivaIncluido`, y el subtotal cuando no.

## Decisiones
| Comportamiento del legado | Evidencia | Decisión | Por qué |
|---|---|---|---|
| Menú de unas 40 opciones | `app/sales/` y el menú del legado | Solo Inicio, Clientes, Productos, Pedidos y Facturas | Es lo que se migra hoy; el resto sigue en el legado |
| «Direct Invoice» crea pedido, entrega y factura en una pantalla | `sales_order_entry.php?NewInvoice=0` | Crear el pedido y facturarlo desde su detalle | Sigue el contrato del API y cada paso queda visible |
| El cliente bloqueado se puede elegir y falla al guardar | Recorrido del bloque 3 | Mostrarlo deshabilitado con su insignia (CA-P06) | El vendedor no pierde el pedido que ya escribió |
| Textos guardados con entidades HTML | Inventario del explorador | Se muestran decodificados; Blazor codifica al renderizar | El API ya los devuelve limpios (CA-10 de la base común) |
| Montos con el formato de la configuración | Pantallas del legado | `es-EC` con 2 decimales y `$` | Un solo formato en todo el sistema nuevo |
| El PDF imprime el precio guardado (con IVA en Minorista) y como «Sub-total» la suma de las líneas | `app/reporting/rep107.php:185-190`, `:269-270`; `rep109.php:99-106`, `:138-139` | Replicar (CA-P14, CA-P15). El detalle en pantalla sigue mostrando `subtotal = total − IVA` | El cliente recibe el mismo documento en los dos sistemas |
| Con IVA 0 el PDF omite la línea del impuesto | `app/reporting/rep107.php:283-284`; `rep109.php:160-161` | No replicar: `doc-iva` sale siempre | El test de paridad lee ese valor |
| El PDF trae además datos de la empresa y del cliente, comentarios y el total en letras; el pedido sin IVA incluido repite el subtotal | `app/reporting/rep107.php`, `rep109.php:149-153` | Fuera de alcance | No son datos de las líneas ni de los totales |
| Con la preferencia `alternative_tax_include_on_docs` el PDF agrega «Total sin IVA» | `app/reporting/rep107.php:292-308` | No replicar: la preferencia está en 0 | Verificado en `0_sys_prefs` el 2026-12-14 |
| Impresión con PDF armado en el servidor con TCPDF | `reporting/rep107.php`, `rep109.php` y `reporting/includes/pdf_report.inc` | Una página Blazor con CSS de impresión; el PDF lo hace el navegador («Guardar como PDF») | No se porta TCPDF ni se agrega una librería de PDF; el contenido se prueba con Playwright igual que las pantallas |

## Diseño elegido
El aspecto lo mandan dos frames de Figma, traducidos a tokens y componentes en `src/Andina.Ventas.Web/CLAUDE.md`:
- [Entrada](https://www.figma.com/design/A5XzYfZZK93aSIeNk4D0mp/taller-frontend-viamatica--Community-?node-id=6-145) (`6:145`): pantallas sin sesión.
- [Pedidos](https://www.figma.com/design/A5XzYfZZK93aSIeNk4D0mp/taller-frontend-viamatica--Community-?node-id=6-459) (`6:459`): todas las pantallas con barra y menú.

El lienzo de `/design` (https://claude.ai/artifact/4Xgye8RB6htALsX8QARy5e) sigue mandando en la distribución del contenido de las pantallas que Figma no dibuja; para «Nuevo pedido», la **opción B** (artboard `PedidoNuevoB`). Si el lienzo y Figma difieren en aspecto, manda Figma.

### Regla para pantallas nuevas y migraciones
- Se construyen con la estructura, los tokens y los componentes de `src/Andina.Ventas.Web/CLAUDE.md`. Una pantalla sin frame propio toma el aspecto de «Pedidos».
- Ningún color ni tamaño se copia de Figma al código: se usa el token. Si falta uno, se agrega primero al design system.
- Si un frame no dibuja algo que pide un criterio (como `salir` o `entregar`), manda el criterio. Si dibuja algo que ningún criterio pide, no se construye hasta que lo tenga.

### Dibujado en Figma, sin criterio todavía
No se implementa en una migración hasta que tenga su CA y, si necesita datos, su ruta en `docs/contrato-api.md`:
- Entrada: «Recordar usuario» y el botón para ver la contraseña.
- Barra: búsqueda global con `Ctrl K`, notificaciones, avatar y «Ventas · Matriz».
- Menú: la sección «Próximamente» (Cotizaciones, Ajustes) y la tarjeta «Corte 1 migrado».
- Pedidos: buscador, filtro por estado con contadores, filtro por mes, columnas «Líneas» y «Acciones», y paginación.

### Layout (común a las pantallas con sesión)
Opción elegida: frame «pedidos» de Figma (`6:459`). No aplica a `/entrar` ni a las de impresión.
- Distribución: barra superior de lado a lado, con logo y marca a la izquierda y usuario y salida a la derecha; menú lateral de 232px; contenido con migas, título y la acción principal a su derecha, y cada bloque en una `Tarjeta`.
- Componentes: `MainLayout`, `MenuPrincipal` (opciones con icono), `Boton` secundario para salir, `Tarjeta`.
- Títulos: «Comercial Andina»; menú «Inicio», «Clientes», «Productos», «Pedidos», «Facturas»; migas «Inicio / {pantalla}».
- Botones: «Salir» (Figma no lo dibuja; lo pide `salir`).
- Errores: «No tienes permiso para esta opción» (CA-13 de `specs/acceso.md`); ante un fallo no controlado, «Ocurrió un error inesperado.» con el enlace «Recargar».
- Estado vacío: no aplica.

### Entrar (`/entrar`)
Opción elegida: frame «entrada» de Figma (`6:145`).
- Distribución: dos columnas; panel de marca a la izquierda y formulario centrado a la derecha, sin `Tarjeta`, con el error debajo del botón. Bajo 900px queda solo el formulario.
- Componentes: `Campo` con icono (persona, candado), `Boton` primario a todo el ancho, `Aviso`.
- Títulos: «Entrar», con el subtítulo «Usa tu usuario de Comercial Andina.»; etiquetas «Usuario» y «Contraseña». Panel: «Comercial Andina», «Pedidos y facturas en un solo lugar.», «El sistema de ventas migrado, con los mismos datos del legado y una cara nueva.» y, al pie, «Sistema de ventas · versión .NET 10».
- Botones: «Entrar».
- Errores: el mensaje del API, tal cual. Con credenciales malas, «Usuario o clave incorrectos» (CA-02 y CA-12 de `specs/acceso.md`); el texto que dibuja Figma no se usa. Sin conexión, «No se pudo conectar con el API».
- Estado vacío: no aplica.

«Sin definir» significa que el lienzo no lo dibuja.

### Inicio
- Distribución: título y acción; tres indicadores en fila; debajo, los pedidos por facturar (número, cliente, fecha, total).
- Componentes: `Boton` primario, `Indicador`, `Tarjeta`, `Tabla`, `Monto`.
- Títulos: «Inicio», «Pedidos pendientes», «Facturado hoy», «Última factura», «Por facturar».
- Botones: «Nuevo pedido».
- Estado vacío: sin definir.

### Clientes
- Distribución: título; buscador; tabla con código, nombre, lista, descuento y estado.
- Componentes: `Tarjeta`, `Campo`, `Tabla`, `Insignia` («Exento», «Bloqueado»).
- Títulos: «Clientes»; etiqueta del buscador «Buscar por nombre o código».
- Botones: ninguno.
- Estado vacío: «Ningún cliente coincide con la búsqueda. Borra el texto para verlos todos.»

### Productos
- Distribución: título; tabla con código, descripción, precio final Minorista e IVA.
- Componentes: `Tarjeta`, `Tabla`, `Monto`.
- Títulos: «Productos».
- Botones: ninguno.
- Estado vacío: sin definir.

### Pedidos (lista)
Opción elegida: frame «pedidos» de Figma (`6:459`), sin lo que está en «Dibujado en Figma, sin criterio todavía».
- Distribución: migas, título y acción a la derecha; debajo, una `Tarjeta` con la tabla de número (enlace al detalle), cliente, fecha, estado y total (a la derecha).
- Componentes: `Boton` primario con icono «+», `Tarjeta`, `Tabla`, `Insignia` («Pendiente», «Entregado», «Facturado»), `Monto`, `EstadoVacio`, `Aviso`.
- Títulos: «Pedidos»; migas «Inicio / Pedidos»; columnas «Número», «Cliente», «Fecha», «Estado», «Total».
- Botones: «Nuevo pedido».
- Errores: el mensaje del API en un `Aviso`; sin conexión, «No se pudo conectar con el API».
- Estado vacío: «Aún no hay pedidos. Crea el primero.», con «Crea el primero» como enlace. Mientras carga, «Cargando…».

### Nuevo pedido (opción B)
- Distribución: dos columnas, apiladas en pantallas angostas. Izquierda: producto, cantidad y agregar; debajo, las líneas (producto por código, cantidad, precio, importe, acción). Derecha: cliente y sus condiciones, subtotal, IVA, total y guardar.
- Componentes: `Tarjeta`, `Campo`, `Boton` primario y secundario, `Tabla`, `Monto`, `EstadoVacio`, y `Aviso` para el error del API (sin dibujar; va sobre las dos columnas).
- Títulos: «Nuevo pedido»; etiquetas «Producto», «Cantidad», «Cliente», «Subtotal», «IVA 15 %», «Total».
- Botones: «Agregar línea», «Quitar», «Guardar pedido».
- Estado vacío: «Aún no hay líneas. Elige un producto y agrégalo.»
- Validación: «La cantidad debe ser mayor que cero».
- En el `<select>` de cliente, «· Exento» y «· Bloqueado» van como texto, porque una opción no admite una `Insignia`.

### Detalle del pedido
- Distribución: número y estado, con las acciones a la derecha; datos del pedido; líneas y, debajo a la derecha, los totales.
- Componentes: `Tarjeta`, `Boton` secundario («Imprimir») y primario («Facturar»), `Insignia`, `Tabla`, `Monto`, `Aviso`.
- Títulos: «Pedido {número}»; datos «Cliente», «Fecha», «Entrega», «Precios».
- Botones: «Imprimir», «Facturar».
- Estado vacío: no aplica. Error: «El pedido ya está facturado.»

### Facturas
- Distribución: título; tabla con número, cliente, fecha y total.
- Componentes: `Tarjeta`, `Tabla`, `Monto`.
- Títulos: «Facturas».
- Botones: ninguno.
- Estado vacío: sin definir.

### Detalle de la factura
- Distribución: como el detalle del pedido.
- Componentes: `Tarjeta`, `Boton` primario, `Insignia` («Facturado»), `Tabla`, `Monto`.
- Títulos: «Factura {número}»; datos «Cliente», «Fecha», «Pedido», «Precios».
- Botones: «Imprimir».
- Estado vacío: no aplica.

### Impresión del pedido y de la factura
- Distribución: una hoja A4. Empresa y título con número; cliente y fecha; líneas (código, descripción, cantidad, unidad, precio, descuento, importe); totales abajo a la derecha.
- Componentes: `Tarjeta`, `Tabla`, `Monto`.
- Títulos: «Comercial Andina», «Pedido {número}» o «Factura {número}», «Cliente», «Fecha», «Subtotal», «IVA 15 %» o «IVA 15 % incluido», «Total».
- Botones: «Imprimir», solo en pantalla (lo pide el design system; el lienzo no lo dibuja).
- Estado vacío: no aplica.

### Valores del lienzo que no están en los tokens
No forman parte del diseño elegido hasta que se agreguen a `src/Andina.Ventas.Web/CLAUDE.md` o se reemplacen.

| Valor | Dónde | Token más cercano |
|---|---|---|
| Blanco `#fff` como color de texto | Barra, menú y botón primario | `--superficie` tiene el mismo valor, pero es para fondos |
| Negro `#000000` y gris `#767676` | Impresión: texto y líneas | `--texto`, `--borde` |
| 2px de relleno | Insignias | `--esp-1` (4px) |
| 10px de relleno | Botón «Quitar» | `--esp-2` (8px) o `--esp-3` (12px) |
| 23px de margen y 45px de interlineado | Alinear «Agregar línea»; «Última factura» | `--esp-5` (24px), `--esp-8` (48px) |
| Borde de 2px | Encabezado impreso | 1px |
| Anchos 140, 180, 240, 260, 280, 360, 520 y 560px | Columnas, campos e indicadores | No hay token de anchos |
| Pesos 600 y 700 | Títulos, totales y botones | No hay token de peso |

Además, dos cosas se apartan del design system: el menú pasa arriba cerca de los 800px y no a los 900px, y el número de «Última factura» usa `--t-lg` en lugar de `--t-2xl`.

### Lo que la opción B añade
| Código | Dado | Cuando | Entonces |
|---|---|---|---|
| CA-P17 | Un cliente y líneas en «Nuevo pedido» | Se agrega o quita una línea, o se cambia el cliente | Se ven precio, importe, subtotal, IVA y total calculados por el API, sin guardar nada |

Usa `POST /api/pedidos/calcular` de `docs/contrato-api.md` (CA-33 de `specs/pedidos.md`). El front no calcula precios ni IVA.

### Entregar desde el detalle
| Código | Dado | Cuando | Entonces |
|---|---|---|---|
| CA-P18 | Un pedido Pendiente | Se pulsa `entregar` | Se llama a `POST /api/pedidos/{numero}/entrega` y `estado-pedido` pasa a «Entregado»; el botón `entregar` deja de verse y `facturar` sigue; con 409 muestra el mensaje del API en `error` |

El lienzo no dibuja este botón: es un `Boton` secundario con el texto «Entregar», junto a «Imprimir», y la `Insignia` «Entregado» usa el par de tokens `--info`. Entregar es opcional: `facturar` funciona también con el pedido Pendiente, porque el API crea la entrega (`specs/facturas.md`).

### Fecha de entrega
| Código | Dado | Cuando | Entonces |
|---|---|---|---|
| CA-P19 | Un pedido con `fechaEntrega` | Se abre su detalle | Entre «Fecha» y «Precios» muestra «Entrega» con la fecha en `dd/MM/yyyy`; si viene `null`, muestra «—» |