# Comercial Andina · sistema de ventas en .NET 10

Este repositorio es el sistema nuevo.Estamos migrando esta aplicacion y creando el sistema nuevo. Reemplaza al módulo de ventas de FrontAccounting 2.4.20 (PHP procedural sobre MySQL).

## El legado
- Está en otro repositorio, `fa-legado-ventas`, que se abre como consulta con `--add-dir`. Su ruta cambia en cada máquina.
- Es de solo lectura: nunca se edita, se formatea ni se "arregla". Lo protegen las reglas de permisos y el hook `GuardianLegado`.
- Al citar el legado, usa rutas relativas a su raíz: `app/sales/sales_order_entry.php:120`.
- Para entender el legado usa el subagente `explorador-legado`. No leas archivos del legado completos en la conversación principal.
- Corre en http://localhost/fa-legado-ventas/app/ (XAMPP, con `localhost`) o en http://localhost:8080 (Docker).
- Base del legado (solo lectura): servidor MCP `legado` de `.mcp.json` (DBHub), con sus herramientas `execute_sql` y `search_objects`. Entra con el usuario `claude_lectura`, que solo tiene `SELECT` sobre la base del legado, y devuelve como mucho 200 filas. Antes de escribir SQL, busca la tabla con `search_objects`; pide solo las columnas que necesitas.

## Base de datos compartida (etapa actual)
- La base del legado se llama `fa_legado` con XAMPP y con Docker; solo cambia el puerto (3306 o 3307).
- El sistema nuevo usa el mismo servidor de base del legado y no migra datos. Lee clientes, productos, precios, impuestos y numeración de `fa_legado` (prefijo de tablas `0_`, configurable en `Legado:Prefijo`) y guarda lo que crea en el esquema `andina_nuevo`.
- Cada aplicación tiene su usuario: el legado usa `fa_legado`; el sistema nuevo usa `andina_app`, que solo puede leer `fa_legado` y es dueño de `andina_nuevo`. Claude consulta con `claude_lectura`, que solo lee `fa_legado`. Los tres se crean con `db/base-compartida.sql`, que se ejecuta como root en DBeaver o HeidiSQL.
- Nunca se escribe en las tablas de `fa_legado` desde el sistema nuevo, ni con SQL a mano.
- Con Docker la base está en el puerto 3307. Se definen una vez, como variables de usuario: `ConnectionStrings__Legado` y `ConnectionStrings__Nuevo` (las del API, con `Port=3307;AllowPublicKeyRetrieval=true;SslMode=None`), y `LEGADO_URL=http://localhost:8080/` (la de la paridad). La conexión del MCP ya viene en el `.mcp.json` de Docker del bloque 4. Si existe la variable `LEGADO_DSN`, manda sobre ese archivo: o se borra o tiene que apuntar a `127.0.0.1:3307/fa_legado`.
- En producción esto es un paso intermedio: dos sistemas sobre las mismas tablas quedan atados al esquema del legado, así que cuando el legado se apague los datos pasan a un modelo propio.

## Flujo que se migra
Cotización → Pedido → Nota de entrega → Factura. Cobros quedan fuera de esta etapa.

## Cómo trabajamos (SDD)
1. Ninguna funcionalidad se escribe sin su spec en `specs/`.
2. Cada criterio de aceptación de la spec tiene una prueba xUnit con su número (`CA-03`).
3. Los casos dorados de `docs/casos-dorados.md` son la prueba de equivalencia con el legado. Sus escenarios están en `tests/Andina.Ventas.Paridad/escenarios.json`.
4. El contrato HTTP está en `docs/contrato-api.md`. El test de paridad y las pantallas lo usan tal cual.
5. Las pantallas tienen su spec, `specs/pantallas.md`, con el diseño elegido en `/design` y sus atributos `data-prueba`. Incluye la impresión del pedido y de la factura (CA-P14 a CA-P16): páginas Blazor con CSS de impresión, sin portar TCPDF.
6. Si el legado tiene un error, la spec dice si se replica o se corrige. Nunca se decide en el código.

## Stack
- .NET 10, C#, solución `Andina.Ventas.slnx` en la raíz
- `src/Andina.Ventas.Dominio`: entidades y reglas, sin paquetes NuGet (arquitectura hexagonal)
- `src/Andina.Ventas.Api`: Minimal API en http://localhost:5280, EF Core 9 con Pomelo (MySQL/MariaDB) en `Datos/`: `LegadoContext` de solo lectura y `NuevoContext`
- `src/Andina.Ventas.Web`: Blazor con renderizado interactivo de servidor, http://localhost:5290. Su design system está en `src/Andina.Ventas.Web/CLAUDE.md` y se carga solo al trabajar en esa carpeta
- `tests/Andina.Ventas.Pruebas`: xUnit y bUnit, sin base real
- `tests/Andina.Ventas.Paridad`: test de paridad con Playwright contra el legado y el sistema nuevo; no está en la solución, se corre con `/paridad`

## Comandos
- Compilar: `dotnet build Andina.Ventas.slnx`
- Probar: `dotnet test Andina.Ventas.slnx`
- Paridad: `/paridad <frente>`, que llama al subagente `verificador-paridad`. Por dentro es `dotnet test tests/Andina.Ventas.Paridad -e PARIDAD_FRENTE=<frente>`: el test levanta el API (y el front en `pantallas`) y los apaga al terminar. En `pantallas` también imprime pedido y factura en los dos sistemas y deja los PDF en `paridad-resultados/impresion/`
- Ver la app: `dotnet run --project src/Andina.Ventas.Api --urls http://localhost:5280` y, en otra terminal, `dotnet run --project src/Andina.Ventas.Web --urls http://localhost:5290`

## Reglas de dinero
- Montos en `decimal`, nunca `double`. Redondeo a 2 decimales con `MidpointRounding.AwayFromZero`, solo al total de cada línea y al IVA del documento.
- IVA 15 %. Tarifa 0 % para los productos marcados exentos.

## Cuidar el contexto
- Al terminar un frente, `/clear` antes de empezar otro.
- Inventarios del legado en `docs/inventario/`: léelos antes de pedir otra exploración.

## Más detalle
- Reglas del código .NET: `.claude/rules/dotnet.md` (se cargan al tocar `src/` o `tests/`)