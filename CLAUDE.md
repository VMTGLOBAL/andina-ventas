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
- La clave de `andina_app` no va en ningún archivo versionado. `appsettings.json` trae las cadenas sin clave; la cadena completa se define en `dotnet user-secrets` (`dotnet user-secrets set "ConnectionStrings:Legado" "<cadena>" --project src/Andina.Ventas.Api`, igual con `Nuevo`; solo se leen en Development) o en las variables de entorno `ConnectionStrings__Legado` y `ConnectionStrings__Nuevo`. Si están las dos, mandan las variables de entorno. La paridad toma `PARIDAD_CONEXION` o `ConnectionStrings__Legado`.
- Con Docker la base está en el puerto 3307. Se definen una vez, como variables de usuario: `ConnectionStrings__Legado` y `ConnectionStrings__Nuevo` (las del API, con `Port=3307;AllowPublicKeyRetrieval=true;SslMode=None`), y `LEGADO_URL=http://localhost:8080/` (la de la paridad). La conexión del MCP ya viene en el `.mcp.json` de Docker del bloque 4. Si existe la variable `LEGADO_DSN`, manda sobre ese archivo: o se borra o tiene que apuntar a `127.0.0.1:3307/fa_legado`.
- En producción esto es un paso intermedio: dos sistemas sobre las mismas tablas quedan atados al esquema del legado, así que cuando el legado se apague los datos pasan a un modelo propio.

## Flujo que se migra
Acceso (login y menú por rol) → Cotización → Pedido → Nota de entrega → Factura. Cobros quedan fuera de esta etapa.

Se migra por cortes. Corte 1, el flujo feliz: entrar → menú → crear pedido → entregar → facturar → imprimir, con la paridad en verde en los cuatro casos dorados. Corte 2: cotizaciones, modificar, cancelar, convertir y concurrencia. El plan y el registro de cambios del proceso están en `docs/plan-actualizado.md`.

Los usuarios son los del legado: el sistema nuevo valida contra `0_users` y `0_security_roles` en solo lectura (`specs/acceso.md`).

## Cómo trabajamos (SDD)
1. Ninguna funcionalidad se escribe sin su spec en `specs/`.
2. Cada criterio de aceptación de la spec tiene una prueba xUnit con su número (`CA-03`).
3. Los casos dorados de `docs/casos-dorados.md` son la prueba de equivalencia con el legado. Sus escenarios están en `tests/Andina.Ventas.Paridad/escenarios.json`.
4. El contrato HTTP está en `docs/contrato-api.md` y es la única fuente: las specs nombran sus rutas, no las repiten. El test de paridad y las pantallas lo usan tal cual. Si una spec y el contrato se contradicen, se detiene el trabajo y se corrige la spec.
5. Las pantallas tienen su spec, `specs/pantallas.md`, con el diseño elegido (frames de Figma, traducidos a tokens y componentes en `src/Andina.Ventas.Web/CLAUDE.md`) y sus atributos `data-prueba`. Toda pantalla nueva o migrada mantiene ese diseño. Incluye la impresión del pedido y de la factura (CA-P14 a CA-P16): páginas Blazor con CSS de impresión, sin portar TCPDF.
6. Si el legado tiene un error, la spec dice si se replica o se corrige. Nunca se decide en el código. En esta etapa los errores de dinero se replican (decisión del 2026-12-12); lo que se corregirá después está en «Correcciones pendientes» de cada spec.
7. Un `migrador` recibe como mucho 12 criterios por pasada. Las specs más grandes llevan la columna «Corte».

## Decisiones
- 2026-12-16 · Claves y HTTPS (criterios CA-23 a CA-28 de `specs/acceso.md`). Las claves del legado están en MD5 sin sal. La primera vez que un usuario entra con su clave correcta, el sistema nuevo guarda en `andina_nuevo` un hash con `PasswordHasher` de ASP.NET Core Identity (PBKDF2 con sal) y desde entonces lo valida contra ese hash, no contra MD5; si su clave cambia en el legado, el hash deja de valer y se genera otro en el siguiente login. Cada hash va firmado con `Claves:Firma` (user-secrets o `Claves__Firma`), así que poder escribir en `andina_nuevo` no basta para entrar como otro. `fa_legado` no se escribe: su MD5 sigue ahí mientras viva el legado. Fuera de Development, el API y la Web usan redirección a HTTPS y HSTS, y la cookie de sesión es `Secure`, `HttpOnly` y `SameSite=Lax`.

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
- Spec de un frente: `/spec-modulo <frente>` (inventario con `explorador-legado` y spec en borrador)
- Migrar un frente: `/migrar-frente <frente> [corte]`, con el subagente `migrador`
- Migrar todo el corte: `/migrar-todo [corte]`: dos carriles en paralelo (API y Web), cada uno en su worktree, y al final la paridad de `pedidos`, `facturas` y `pantallas` en serie
- Paridad: `/paridad <frente>`, que llama al subagente `verificador-paridad`. Por dentro es `dotnet test tests/Andina.Ventas.Paridad -e PARIDAD_FRENTE=<frente>`: el test levanta el API (y el front en `pantallas`) y los apaga al terminar. En `pantallas` también imprime pedido y factura en los dos sistemas y deja los PDF en `paridad-resultados/impresion/`
- Ver la app: `dotnet run --project src/Andina.Ventas.Api --urls http://localhost:5280` y, en otra terminal, `dotnet run --project src/Andina.Ventas.Web --urls http://localhost:5290`

## Reglas de dinero
- Montos en `decimal`, nunca `double`. Redondeo a 2 decimales con `MidpointRounding.AwayFromZero`, solo al total de cada línea y al IVA del documento.
- IVA 15 %. Tarifa 0 % para los productos marcados exentos.
- Las fórmulas exactas (lista con IVA incluido, lista Mayorista, cliente exento) están en «Reglas de dinero» de `specs/base-comun.md`. Replican al legado, también donde añade el redondeo del precio derivado y el del neto por línea.

## Cuidar el contexto
- Al terminar un frente, `/clear` antes de empezar otro.
- Inventarios del legado en `docs/inventario/`: léelos antes de pedir otra exploración.

## Más detalle
- Reglas del código .NET: `.claude/rules/dotnet.md` (se cargan al tocar `src/` o `tests/`)