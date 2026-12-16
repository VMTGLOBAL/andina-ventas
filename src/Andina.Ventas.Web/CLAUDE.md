# Front de Comercial Andina · design system

Claude carga este archivo solo cuando trabaja en `src/Andina.Ventas.Web/`. Es la fuente de verdad del aspecto del sistema: `/design` lo usa para dibujar y el migrador para construir. Si una pantalla necesita algo que no está aquí, se agrega aquí primero.

## Referencia en Figma
Archivo [taller-frontend-viamatica](https://www.figma.com/design/A5XzYfZZK93aSIeNk4D0mp/taller-frontend-viamatica--Community-), frames [entrada](https://www.figma.com/design/A5XzYfZZK93aSIeNk4D0mp/taller-frontend-viamatica--Community-?node-id=6-145) (`6:145`) y [pedidos](https://www.figma.com/design/A5XzYfZZK93aSIeNk4D0mp/taller-frontend-viamatica--Community-?node-id=6-459) (`6:459`). Decisiones del 2026-12-16:
- Toda pantalla nueva o migrada sigue el aspecto de esos dos frames: `entrada` para lo que se ve sin sesión y `pedidos` para todo lo que lleva barra y menú. No aplica a las de impresión.
- En colores manda Figma. La excepción es `--texto-tenue`, oscurecido para cumplir AA.
- La fuente es `--fuente` (Segoe UI). Inter, la de Figma, no se usa.
- Lo que Figma dibuja no autoriza funcionalidad: un control que hace algo nuevo necesita antes su criterio en `specs/pantallas.md`.

## Principios
- Pantallas de trabajo diario para vendedores: claridad antes que adorno. Una acción principal por pantalla.
- Los números mandan: montos alineados a la derecha, con cifras del mismo ancho.
- Español de Ecuador. Montos `$ 1.234,50`, fechas `dd/MM/yyyy`, textos en oración («Nuevo pedido», no «NUEVO PEDIDO»).

## Tokens (en `wwwroot/app.css`, dentro de `:root`)
Ningún color, tamaño o sombra se escribe fuera de estos tokens.

| Token | Valor | Uso |
|---|---|---|
| `--marca-900` | `#5C0A1A` | Barra superior y menú lateral |
| `--marca-700` | `#B3122E` | Enlaces, botón primario |
| `--marca-100` | `#F7D9DE` | Opción activa del menú, fila seleccionada |
| `--acento-600` | `#8C0F24` | Indicadores, foco |
| `--acento-100` | `#FBEFF1` | Fondo de indicadores |
| `--texto` | `#1b2330` | Texto principal |
| `--texto-suave` | `#5a6474` | Etiquetas, ayudas (`--texto-2` en Figma) |
| `--texto-tenue` | `#6a6e76` | Placeholders, iconos de campo, texto terciario (en Figma `#8a8f99`, que no cumple AA) |
| `--borde` | `#EADFE1` | Bordes de contenedores y separadores |
| `--borde-campo` | `#cfc3c6` | Borde de inputs, selects y checkboxes |
| `--fondo` | `#F7F3F4` | Fondo de la página |
| `--superficie` | `#ffffff` | Tarjetas, tablas, formularios |
| `--exito` / `--exito-fondo` | `#1e6b3c` / `#e4f3ea` | Facturado |
| `--aviso` / `--aviso-fondo` | `#7a4f00` / `#fff3d6` | Pendiente |
| `--error` / `--error-fondo` | `#a8231b` / `#fdecea` | Bloqueado, errores |
| `--info` / `--info-fondo` | `#1f4b8f` / `#e8eef8` | Exento |
| `--fuente` | `"Segoe UI Variable", "Segoe UI", system-ui, sans-serif` | Todo el texto |
| `--t-sm` `--t-base` `--t-lg` `--t-xl` `--t-2xl` | `14px` `16px` `20px` `24px` `30px` | Ayuda, cuerpo, subtítulo, título, cifra de indicador |
| `--esp-1` … `--esp-8` | `4px` `8px` `12px` `16px` `24px` `32px` `40px` `48px` | Márgenes y rellenos, siempre de esta escala |
| `--radio` / `--radio-lg` | `8px` / `12px` | Controles / tarjetas |
| `--sombra` | `0 1px 2px rgb(92 10 26 / .08), 0 2px 8px rgb(92 10 26 / .06)` | Solo tarjetas |

Tamaños de Figma que no están en la escala: 12px y 13px se hacen con `--t-sm`, 15px con `--t-base` y 28px con `--t-2xl`. No se crean tamaños intermedios. Pesos: 400 en texto, 600 en etiquetas y botones, 700 en títulos.

## Estructura de la página
- Barra superior de 56px en `--marca-900`: logo (cuadro `--marca-700` con una «A» en `--superficie`, `--radio`) y «Comercial Andina» en `--t-lg`; a la derecha, el usuario y «Salir».
- Menú lateral de 232px en `--marca-900` con Inicio, Clientes, Productos, Pedidos y Facturas, cada opción con su icono a la izquierda. La opción actual lleva fondo `--marca-100`, texto `--marca-900` y `aria-current="page"`. Bajo 900px de ancho el menú pasa arriba, en una fila.
- Contenido sobre `--fondo`, con ancho máximo de 1200px y relleno `--esp-6`. Arriba las migas («Inicio / Pedidos») en `--t-sm` y `--texto-suave`; debajo el título de pantalla en `--t-xl`, con la acción principal a la derecha.

## Estructura sin sesión
- Dos columnas a toda la altura. Izquierda (algo más de la mitad) en `--marca-900`, con círculos decorativos en `--acento-600`: logo y «Comercial Andina» arriba, titular en `--t-2xl` y texto de apoyo al centro, versión del sistema abajo en `--t-sm`. Texto en `--superficie` y `--marca-100`.
- Derecha en `--superficie`, con el formulario centrado, de 400px de ancho máximo y sin `Tarjeta`: título en `--t-2xl`, subtítulo en `--texto-suave`, campos, botón primario a todo el ancho y el `Aviso` debajo del botón.
- Bajo 900px de ancho queda solo la columna del formulario.

## Componentes (en `Components/Ui/`)
| Componente | Regla |
|---|---|
| `Tarjeta` | Superficie, `--radio-lg`, `--sombra`, relleno `--esp-5`. Si solo contiene una `Tabla`, relleno `--esp-2`. |
| `Indicador` | Tarjeta con etiqueta en `--t-sm` y cifra en `--t-2xl`; fondo `--acento-100`. |
| `Tabla` | Encabezado en `--t-sm`, 600, `--texto-suave` sobre `--acento-100`; filas de 48px, separadores `--borde`; columnas de monto a la derecha con `font-variant-numeric: tabular-nums`. Con más de 10 filas, encabezado fijo. |
| `Boton` | Variantes `primario` (fondo `--marca-700`, texto blanco), `secundario` (borde `--borde`), `contorno` (fondo `--superficie`, borde y texto `--marca-700`; acciones dentro de una fila y filtros), `fantasma` (sin borde ni fondo, texto `--marca-700`; acciones menores como «Imprimir» en una fila) y `peligro` (`--error`). Alto mínimo 40px, `--radio`. Siempre con texto; puede llevar un icono a la izquierda. |
| `Insignia` | Píldora con un punto del color del texto antes del estado. Estado con su par de tokens: Pendiente aviso, Facturado éxito, Bloqueado error, Exento info. Texto, nunca solo color. |
| `Campo` | Etiqueta arriba en `--t-sm`, 600, `--texto`; control de 44px con borde `--borde-campo`, icono opcional a la izquierda y placeholder en `--texto-tenue`; ayuda o error debajo en `--t-sm`. El error usa `--error` y `aria-describedby`. |
| `Monto` | `$ ` + `N2` con cultura `es-EC`, y `data-valor` con el valor invariante (`34.50`). |
| `EstadoVacio` | Texto que dice qué falta y la acción para empezar («Aún no hay pedidos. Crea el primero»). |
| `Aviso` | Mensaje de error del API, con `role="alert"`: fondo `--error-fondo`, texto `--error`, icono de alerta a la izquierda y borde de 4px `--error` solo en el lado izquierdo, `--radio`. |

## Impresión (pedido y factura)
- Las páginas `/pedidos/{numero}/imprimir` y `/facturas/{numero}/imprimir` usan un layout propio, sin menú ni barra superior, con renderizado estático (sin `@rendermode`): se abren y se imprimen sin esperar al circuito.
- Documento en una `Tarjeta` de 800px de ancho máximo: arriba «Comercial Andina», el título («Factura» o «Pedido») y el número en `--t-xl`; luego fecha y cliente; la tabla de líneas con código, descripción, cantidad, unidad, precio, descuento e importe; al pie subtotal, IVA («IVA 15 % incluido» si los precios lo traen) y total con `Monto`. Los valores replican el PDF del legado (CA-P14 de `specs/pantallas.md`).
- `@media print`: hoja A4 con márgenes de 15mm, negro sobre blanco, sin sombras ni fondos, sin botones; la tabla no se corta dentro de una fila (`break-inside: avoid`).
- En pantalla, un botón «Imprimir» que llama a `window.print()` con un módulo JS de una línea en `wwwroot/`.

## Accesibilidad
- Contraste AA. Foco visible en todo control: `outline: 3px solid var(--acento-600); outline-offset: 2px`.
- Sobre fondo `--marca-900` (barra superior y menú lateral) el contorno de foco es `--marca-100`, porque `--acento-600` no se ve. Solo ahí; en el resto se mantiene `--acento-600`.
- Cada control tiene `<label>`. Las tablas usan `<th scope="col">`.
- Todo se puede hacer con teclado. No se usa solo color para dar un estado.

## Reglas de Blazor
- Renderizado `InteractiveServer`. El proyecto web no referencia a `Api` ni usa EF Core: habla con el API solo por `IApiVentas` (en `Servicios/`, `HttpClient` tipado con la dirección de `Api:Url`).
- Pantallas en `Components/Pantallas/`, una por ruta. Estilos de cada componente en su `.razor.css`; globales y tokens en `wwwroot/app.css`.
- Los iconos son SVG en línea, de trazo, con `currentColor` y `aria-hidden="true"`.
- Sin Bootstrap ni otro framework de CSS o de iconos: borra `wwwroot/lib/bootstrap` y su `<link>` si la plantilla los trae.
- Los atributos `data-prueba` de `specs/pantallas.md` son el contrato con el test de paridad: no se quitan ni se renombran. Cada pantalla muestra `<span data-prueba="lista" hidden></span>` solo cuando `RendererInfo.IsInteractive`.
- Pruebas con bUnit 2.x en `tests/Andina.Ventas.Pruebas/Pantallas/`, con un doble de `IApiVentas`. Cada prueba llama a `Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true))` antes de renderizar.