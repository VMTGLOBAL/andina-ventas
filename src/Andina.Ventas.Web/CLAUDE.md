# Front de Comercial Andina · design system

Claude carga este archivo solo cuando trabaja en `src/Andina.Ventas.Web/`. Es la fuente de verdad del aspecto del sistema: `/design` lo usa para dibujar y el migrador para construir. Si una pantalla necesita algo que no está aquí, se agrega aquí primero.

## Principios
- Pantallas de trabajo diario para vendedores: claridad antes que adorno. Una acción principal por pantalla.
- Los números mandan: montos alineados a la derecha, con cifras del mismo ancho.
- Español de Ecuador. Montos `$ 1.234,50`, fechas `dd/MM/yyyy`, textos en oración («Nuevo pedido», no «NUEVO PEDIDO»).

## Tokens (en `wwwroot/app.css`, dentro de `:root`)
Ningún color, tamaño o sombra se escribe fuera de estos tokens.

| Token | Valor | Uso |
|---|---|---|
| `--marca-900` | `#13294b` | Barra superior y menú lateral |
| `--marca-700` | `#1f4b8f` | Enlaces, botón primario |
| `--marca-100` | `#e8eef8` | Opción activa del menú, fila seleccionada |
| `--acento-600` | `#0f7f73` | Indicadores, foco |
| `--acento-100` | `#e2f4f1` | Fondo de indicadores |
| `--texto` | `#1b2330` | Texto principal |
| `--texto-suave` | `#5a6474` | Etiquetas, ayudas |
| `--borde` | `#d8dee8` | Bordes y separadores |
| `--fondo` | `#f5f7fa` | Fondo de la página |
| `--superficie` | `#ffffff` | Tarjetas, tablas, formularios |
| `--exito` / `--exito-fondo` | `#1e6b38` / `#e5f3e9` | Facturado |
| `--aviso` / `--aviso-fondo` | `#7a4f00` / `#fff3d6` | Pendiente |
| `--error` / `--error-fondo` | `#a8231b` / `#fdebea` | Bloqueado, errores |
| `--info` / `--info-fondo` | `#1f4b8f` / `#e8eef8` | Exento |
| `--fuente` | `"Segoe UI Variable", "Segoe UI", system-ui, sans-serif` | Todo el texto |
| `--t-sm` `--t-base` `--t-lg` `--t-xl` `--t-2xl` | `14px` `16px` `20px` `24px` `30px` | Ayuda, cuerpo, subtítulo, título, cifra de indicador |
| `--esp-1` … `--esp-8` | `4px` `8px` `12px` `16px` `24px` `32px` `40px` `48px` | Márgenes y rellenos, siempre de esta escala |
| `--radio` / `--radio-lg` | `8px` / `12px` | Controles / tarjetas |
| `--sombra` | `0 1px 2px rgb(19 41 75 / .08), 0 2px 8px rgb(19 41 75 / .06)` | Solo tarjetas |

## Estructura de la página
- Barra superior de 56px en `--marca-900` con «Comercial Andina» y el nombre de la pantalla.
- Menú lateral de 232px con Inicio, Clientes, Productos, Pedidos y Facturas. La opción actual lleva fondo `--marca-100` y `aria-current="page"`. Bajo 900px de ancho el menú pasa arriba, en una fila.
- Contenido con ancho máximo de 1200px y relleno `--esp-6`. Título de pantalla en `--t-xl`, con la acción principal a la derecha.

## Componentes (en `Components/Ui/`)
| Componente | Regla |
|---|---|
| `Tarjeta` | Superficie, `--radio-lg`, `--sombra`, relleno `--esp-5`. |
| `Indicador` | Tarjeta con etiqueta en `--t-sm` y cifra en `--t-2xl`; fondo `--acento-100`. |
| `Tabla` | Encabezado en `--t-sm` y `--texto-suave`, filas de 44px, separadores `--borde`; columnas de monto a la derecha con `font-variant-numeric: tabular-nums`. Con más de 10 filas, encabezado fijo. |
| `Boton` | Variantes `primario` (fondo `--marca-700`, texto blanco), `secundario` (borde `--borde`) y `peligro` (`--error`). Alto mínimo 40px, `--radio`. Siempre con texto. |
| `Insignia` | Estado con su par de tokens: Pendiente aviso, Facturado éxito, Bloqueado error, Exento info. Texto, nunca solo color. |
| `Campo` | Etiqueta arriba, control de 40px, ayuda o error debajo en `--t-sm`. El error usa `--error` y `aria-describedby`. |
| `Monto` | `$ ` + `N2` con cultura `es-EC`, y `data-valor` con el valor invariante (`34.50`). |
| `EstadoVacio` | Texto que dice qué falta y la acción para empezar («Aún no hay pedidos. Crea el primero»). |
| `Aviso` | Mensaje de error del API, con `role="alert"`. |

## Impresión (pedido y factura)
- Las páginas `/pedidos/{numero}/imprimir` y `/facturas/{numero}/imprimir` usan un layout propio, sin menú ni barra superior, con renderizado estático (sin `@rendermode`): se abren y se imprimen sin esperar al circuito.
- Documento en una `Tarjeta` de 800px de ancho máximo: arriba «Comercial Andina», el título («Factura» o «Pedido») y el número en `--t-xl`; luego fecha y cliente; la tabla de líneas con código, descripción, cantidad, unidad, precio, descuento e importe; al pie subtotal, IVA («IVA 15 % incluido» si los precios lo traen) y total con `Monto`. Los valores replican el PDF del legado (CA-P14 de `specs/pantallas.md`).
- `@media print`: hoja A4 con márgenes de 15mm, negro sobre blanco, sin sombras ni fondos, sin botones; la tabla no se corta dentro de una fila (`break-inside: avoid`).
- En pantalla, un botón «Imprimir» que llama a `window.print()` con un módulo JS de una línea en `wwwroot/`.

## Accesibilidad
- Contraste AA. Foco visible en todo control: `outline: 3px solid var(--acento-600); outline-offset: 2px`.
- Cada control tiene `<label>`. Las tablas usan `<th scope="col">`.
- Todo se puede hacer con teclado. No se usa solo color para dar un estado.

## Reglas de Blazor
- Renderizado `InteractiveServer`. El proyecto web no referencia a `Api` ni usa EF Core: habla con el API solo por `IApiVentas` (en `Servicios/`, `HttpClient` tipado con la dirección de `Api:Url`).
- Pantallas en `Components/Pantallas/`, una por ruta. Estilos de cada componente en su `.razor.css`; globales y tokens en `wwwroot/app.css`.
- Sin Bootstrap ni otro framework de CSS o de iconos: borra `wwwroot/lib/bootstrap` y su `<link>` si la plantilla los trae.
- Los atributos `data-prueba` de `specs/pantallas.md` son el contrato con el test de paridad: no se quitan ni se renombran. Cada pantalla muestra `<span data-prueba="lista" hidden></span>` solo cuando `RendererInfo.IsInteractive`.
- Pruebas con bUnit 2.x en `tests/Andina.Ventas.Pruebas/Pantallas/`, con un doble de `IApiVentas`. Cada prueba llama a `Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true))` antes de renderizar.