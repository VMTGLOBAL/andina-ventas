# Auditoría de seguridad · OWASP Top 10:2025

- **Fecha:** 2026-12-16
- **Versión revisada:** rama `feature/Security`, commit `58f120e`
- **Alcance:** `src/` (API, Dominio y Web), contrastado con la tabla de rutas del API. No se leyeron la carpeta del legado ni `tests/Andina.Ventas.Paridad`.
- **Método:** lectura de código. No se levantó la aplicación, no se lanzaron peticiones, no se consultó la base ni se corrió un escáner de dependencias. Lo que se deduce del código y no se probó en ejecución está marcado **(sin probar)**.
- **Severidad:** supone que el sistema se va a usar en una red con más gente que quien lo desarrolla. Hoy los dos proyectos escuchan en `localhost`, lo que reduce la exposición pero no cambia los hallazgos.

Las rutas de archivo son relativas a `src/`.

## Resumen

| Riesgo | Resultado | Severidad | Hallazgo principal |
|---|---|---|---|
| A01 Broken Access Control | Aplica | **Alta** | El API no pide sesión ni revisa rol en ninguna ruta |
| A02 Security Misconfiguration | Aplica | **Media** | Contraseña de la base en un `appsettings.json` versionado |
| A03 Software Supply Chain Failures | No se puede saber leyendo el código | **Baja** | Sin lock file; el estado de CVE solo lo da un escáner |
| A04 Cryptographic Failures | Aplica | **Alta** | Claves en MD5 sin sal y todo el tráfico en HTTP |
| A05 Injection | No aplica | — | Acceso a datos solo por LINQ; salida codificada por Razor |
| A06 Insecure Design | Aplica | **Alta** | Quien llama fija precio y descuento, hasta facturar en 0 |
| A07 Authentication Failures | Aplica | **Alta** | Login sin límite de intentos; la sesión no se revalida |
| A08 Software or Data Integrity Failures | Aplica | **Media** | El legado puede repetir números de factura ya usados por el sistema nuevo |
| A09 Security Logging and Alerting Failures | Aplica | **Media** | No queda registro de quién factura ni de logins fallidos |
| A10 Mishandling of Exceptional Conditions | Aplica | **Media** | Conflictos de concurrencia y desbordamientos terminan en 500 |

## A01 · Broken Access Control — Aplica · Alta

| # | Hallazgo | Evidencia | Severidad |
|---|---|---|---|
| A01.1 | La tubería del API no tiene autenticación ni autorización, y ninguna de las 15 rutas las exige. | `Andina.Ventas.Api/Program.cs:4-16` | Alta |
| A01.2 | Cualquiera que llegue a `:5280` puede crear pedidos, entregarlos y facturarlos sin credenciales. Las `acciones` `entregar` y `facturar` del rol solo deciden si el front pinta el botón. | `Andina.Ventas.Api/EndpointsPedidos.cs:39`, `EndpointsEntregas.cs:13`, `EndpointsFacturas.cs:35`; `Andina.Ventas.Web/Components/Pantallas/DetallePedido.razor:26,33,88-89` | Alta |
| A01.3 | Lectura anónima de la cartera de clientes (con descuento y estado de bloqueo), de todos los pedidos y de todas las facturas. | `Andina.Ventas.Api/EndpointsBase.cs:33,36`, `EndpointsPedidos.cs:49,52`, `EndpointsFacturas.cs:41,45` | Alta |
| A01.4 | La pantalla Inicio la ve todo rol y carga pedidos y facturas: un usuario sin permiso de pedidos ni de facturas ve pedidos por facturar (cliente y total), lo facturado hoy y la última factura. | `Andina.Ventas.Dominio/Usuario.cs:30`; `Andina.Ventas.Web/Components/Pantallas/Inicio.razor:84-89` | Media |
| A01.5 | `Permiso` deja pasar toda ruta cuyo primer segmento no esté en el menú. Las pantallas actuales están cubiertas (incluidas las de impresión), pero una pantalla nueva con otro prefijo nacería sin control de rol. | `Andina.Ventas.Web/Components/Layout/Permiso.razor:23`; `OpcionMenu.cs:16-20` | Baja |

SSRF (incluido en A01 desde 2025): no se encontró. La dirección del API sale de configuración (`Andina.Ventas.Web/Program.cs:10-11`) y los valores del usuario se escapan antes de ir a la URL (`Servicios/ApiVentas.cs:60`).

## A02 · Security Misconfiguration — Aplica · Media

| # | Hallazgo | Evidencia | Severidad |
|---|---|---|---|
| A02.1 | Usuario y contraseña de `andina_app` escritos en un archivo versionado (el valor no se copia aquí). Ese usuario lee todo `fa_legado`, incluida `0_users` con los hashes de las claves. | `Andina.Ventas.Api/appsettings.json:3-4` | Media (Alta si esa contraseña se usa fuera de una máquina local) |
| A02.2 | El API no registra un manejador de excepciones y su perfil de arranque es `Development`, donde ASP.NET Core activa la página de excepción del desarrollador: un 500 devuelve el stack trace. **(sin probar)** | `Andina.Ventas.Api/Program.cs:4-16`; `Andina.Ventas.Api/Properties/launchSettings.json:10` | Media |
| A02.3 | `/api/salud` es anónima y dice cuál de las dos bases está caída. | `Andina.Ventas.Api/EndpointsBase.cs:23-30` | Baja |
| A02.4 | La aplicación migra el esquema al arrancar, así que el usuario de ejecución necesita permisos de DDL. | `Andina.Ventas.Api/Datos/Registro.cs:54-60` | Baja |

A favor: `AllowedHosts` está limitado a `localhost;127.0.0.1` en los dos proyectos (`Andina.Ventas.Api/appsettings.json:16`, `Andina.Ventas.Web/appsettings.json:14`).

## A03 · Software Supply Chain Failures — No se puede saber leyendo el código · Baja

- Las dependencias directas tienen versión fija (`Andina.Ventas.Api/Andina.Ventas.Api.csproj:11-19`), y `MySqlConnector` ya se subió a mano por una vulnerabilidad conocida de la versión transitiva (`:18-19`).
- No hay `packages.lock.json`, `Directory.Packages.props`, `global.json` ni workflow de CI versionados: las versiones transitivas y el SDK no quedan fijados, y nada revisa vulnerabilidades de forma automática.
- Si hoy alguna dependencia directa o transitiva tiene un CVE abierto no se puede saber leyendo. Haría falta `dotnet list Andina.Ventas.slnx package --vulnerable --include-transitive`.
- La severidad corresponde a lo que sí se ve (ausencia de lock file y de revisión automática).

## A04 · Cryptographic Failures — Aplica · Alta

| # | Hallazgo | Evidencia | Severidad |
|---|---|---|---|
| A04.1 | Las claves se validan contra MD5 sin sal. Con lectura de `0_users`, se recuperan por fuerza bruta o tablas precalculadas. El formato es el del legado (A-02), así que no se cambia solo desde este repositorio. | `Andina.Ventas.Dominio/Usuario.cs:14-16` | Alta |
| A04.2 | No hay TLS, redirección a HTTPS ni HSTS. La clave viaja en claro del navegador al front y del front al API, y la cookie de sesión también va por HTTP. | `Andina.Ventas.Web/Program.cs:18-25`, `Andina.Ventas.Web/Properties/launchSettings.json:8`, `Andina.Ventas.Api/Properties/launchSettings.json:8`, `Andina.Ventas.Web/Servicios/ApiVentas.cs:19` | Alta |
| A04.3 | La cookie no fija `SecurePolicy`; el valor por defecto (`SameAsRequest`) la emite sin `Secure` cuando la petición es HTTP. | `Andina.Ventas.Web/Servicios/ConfiguracionSesion.cs:17-24` | Media |
| A04.4 | Las cadenas de conexión no exigen TLS hacia la base. | `Andina.Ventas.Api/appsettings.json:3-4` | Baja |

## A05 · Injection — No aplica

No se encontró ningún punto de inyección en el código actual.

- **SQL:** todas las consultas son LINQ de EF Core y salen parametrizadas; no hay `FromSql` ni `ExecuteSql` en `src/`. Ejemplos con entrada del usuario: `Andina.Ventas.Api/Datos/RepositoriosLegado.cs:42-43,99`.
- **Nombre de tabla:** el prefijo que se interpola en `ToTable` viene de configuración y se valida con una expresión regular: `Andina.Ventas.Api/Datos/LegadoContext.cs:14-15,179`.
- **XSS:** no hay `MarkupString` ni `AddMarkupContent`; Razor codifica la salida. Ojo a futuro: los textos del legado se decodifican de entidades HTML (`Andina.Ventas.Api/Datos/MapeoLegado.cs:11`), así que pintarlos alguna vez como HTML crudo abriría un XSS almacenado.
- **Redirección tras el login:** `volver` se restringe a rutas locales: `Andina.Ventas.Web/Components/Pantallas/Entrar.razor:70-71`.

## A06 · Insecure Design — Aplica · Alta

| # | Hallazgo | Evidencia | Severidad |
|---|---|---|---|
| A06.1 | `precio` y `descuento` se aceptan de quien llama y ganan a los de la lista y a los del cliente, sin permiso específico ni tope comercial (`descuento` admite 1, es decir 100 %). Sumado a A01.2, un anónimo puede crear un pedido en 0 y facturarlo. Que la pantalla no muestre esos campos no lo impide. | `Andina.Ventas.Dominio/Pedido.cs:53`; `ServicioPedidos.cs:68,72,97-99` | Alta |
| A06.2 | `cantidad` admite 0 en el API; la regla «mayor que cero» solo está en la pantalla. | `Andina.Ventas.Dominio/ServicioPedidos.cs:67`; `Andina.Ventas.Web/Components/Pantallas/NuevoPedido.razor:176` | Baja |
| A06.3 | No hay tope de líneas por pedido ni límite de peticiones, y cada línea dispara varias consultas a la base, incluidas tablas maestras completas. `POST /api/pedidos/calcular` es anónima: un solo cuerpo grande puede ocupar la base mucho tiempo. **(sin probar)** | `Andina.Ventas.Dominio/ServicioPedidos.cs:60-63`; `Andina.Ventas.Api/Datos/RepositoriosLegado.cs:48-53`; `Andina.Ventas.Api/EndpointsPedidos.cs:44` | Media |
| A06.4 | Entregar y facturar no revisan si el cliente fue bloqueado después de crear el pedido. Está documentado como réplica del legado (E-07, F-07); se lista para que la decisión quede a la vista. | `Andina.Ventas.Dominio/ServicioEntregas.cs:12`; `ServicioFacturas.cs:9` | Media |

## A07 · Authentication Failures — Aplica · Alta

| # | Hallazgo | Evidencia | Severidad |
|---|---|---|---|
| A07.1 | `POST /api/sesion` no tiene límite de intentos, bloqueo de cuenta ni espera: se pueden probar claves sin freno. | `Andina.Ventas.Api/EndpointsAcceso.cs:13`; `Andina.Ventas.Dominio/ServicioAcceso.cs:10-17` | Alta |
| A07.2 | Rol, menú y acciones se copian a la cookie al entrar y no se vuelven a comprobar contra `0_users`. Desactivar a un usuario o quitarle permisos no surte efecto mientras siga usando la aplicación, porque la expiración es deslizante y no tiene tope absoluto. | `Andina.Ventas.Web/Servicios/SesionFront.cs:17-24`; `ConfiguracionSesion.cs:23-31` | Media |
| A07.3 | «Salir» solo borra la cookie en ese navegador: no hay revocación en el servidor, así que una copia de la cookie sigue valiendo y se puede renovar. **(sin probar)** | `Andina.Ventas.Web/Servicios/ConfiguracionSesion.cs:40-48,52-54` | Media |
| A07.4 | No hay un `RevalidatingServerAuthenticationStateProvider`. Una pestaña con el circuito de Blazor ya abierto podría seguir entregando o facturando después de cerrar sesión en otra pestaña o de que caduque la cookie. **(sin probar)** | `Andina.Ventas.Web/Program.cs:7-13`; `Andina.Ventas.Web/Components/Pantallas/DetallePedido.razor:98-118` | Media |

A favor: el mensaje de error es el mismo para usuario inexistente, clave incorrecta y usuario inactivo (`Andina.Ventas.Dominio/ServicioAcceso.cs:12-17`), y login y logout validan antiforgery (`Entrar.razor:15`, `ConfiguracionSesion.cs:45`).

## A08 · Software or Data Integrity Failures — Aplica · Media

| # | Hallazgo | Evidencia | Severidad |
|---|---|---|---|
| A08.1 | El sistema nuevo numera con el mayor entre el legado y su propio contador, pero el contador vive en `andina_nuevo`. Por lo que se ve desde `src/`, nada le avisa al legado de los números ya usados, así que el legado podría emitir una factura con el mismo número. **(sin probar; no se leyó el legado)** | `Andina.Ventas.Dominio/Numeracion.cs:59-63`; `Andina.Ventas.Api/Datos/NuevoContext.cs:163-173` | Media |
| A08.2 | `pedido.version` está declarada como token de concurrencia, pero ningún código la incrementa: el control optimista sobre el pedido no hace nada. Hoy evitan la doble entrega y la doble factura los índices únicos. Pasará a importar con el `PUT` del corte 2. | `Andina.Ventas.Api/Datos/NuevoContext.cs:50`; `Andina.Ventas.Dominio/ServicioEntregas.cs:29`; `ServicioFacturas.cs:26`; índices en `Andina.Ventas.Api/Datos/Migrations/20261214145146_Entregas.cs:74-78` y `20261214145444_Facturas.cs:86-96` | Media |

No se encontró deserialización insegura (`System.Text.Json` hacia tipos concretos) ni scripts cargados de terceros (`Andina.Ventas.Web/Components/App.razor:18-20`).

## A09 · Security Logging and Alerting Failures — Aplica · Media

| # | Hallazgo | Evidencia | Severidad |
|---|---|---|---|
| A09.1 | Los logins fallidos y los exitosos no se registran, así que un ataque de fuerza bruta (A07.1) no dejaría rastro. | `Andina.Ventas.Dominio/ServicioAcceso.cs:10-20`; `Andina.Ventas.Api/EndpointsAcceso.cs:13-16` | Media |
| A09.2 | Pedido, entrega y factura no guardan qué usuario los creó, y tampoco se escribe en el log. No se puede reconstruir quién facturó qué. | `Andina.Ventas.Dominio/Pedido.cs:31-45`, `Entrega.cs:6-14`, `Factura.cs:6-17` | Media |
| A09.3 | El API solo escribe dos eventos propios (base que no responde y migración fallida), y `Microsoft.AspNetCore` está en `Warning`, así que las peticiones no quedan registradas. No hay alertas. | `Andina.Ventas.Api/Datos/ComprobadorBases.cs:24`; `Registro.cs:64`; `Andina.Ventas.Api/appsettings.json:12` | Baja |

## A10 · Mishandling of Exceptional Conditions — Aplica · Media

| # | Hallazgo | Evidencia | Severidad |
|---|---|---|---|
| A10.1 | El middleware de errores solo atrapa `BadHttpRequestException`. Si dos peticiones compiten por el mismo número o por el mismo pedido, la segunda lanza `DbUpdateException` o `DbUpdateConcurrencyException` y sale como 500, sin el cuerpo `{ "error" }` ni el 409 que define el contrato. **(sin probar)** | `Andina.Ventas.Api/Errores.cs:43`; `Andina.Ventas.Api/Datos/NuevoContext.cs:31,125,141,153` | Media |
| A10.2 | `cantidad` y `precio` no tienen máximo. Valores muy grandes desbordan `decimal` al multiplicar (`OverflowException`) o exceden `decimal(18,2)` al guardar. **(sin probar)** | `Andina.Ventas.Dominio/ServicioPedidos.cs:67-72`; `CalculadoraIva.cs:8`; `Andina.Ventas.Api/Datos/NuevoContext.cs:103-107` | Media |
| A10.3 | Un solo cliente del legado cuya lista de precios no exista hace fallar el mapeo con `KeyNotFoundException`, y con él `GET /api/clientes` entera. | `Andina.Ventas.Api/Datos/MapeoLegado.cs:35,48` | Baja |
| A10.4 | Si falla la migración de `andina_nuevo`, el error se registra y el API arranca igual, posiblemente con un esquema a medias. Es deliberado, para que `/api/salud` responda. | `Andina.Ventas.Api/Datos/Registro.cs:53,62-65` | Baja |

## Corrección a la tabla de rutas anterior

El inventario de rutas previo decía que la concurrencia la cubrían «los tokens `numeracion.ultimo` y `pedido.version`, y las FK únicas». Lo de `pedido.version` no es cierto: el token existe, pero nunca cambia de valor (ver A08.2). Las otras dos protecciones sí están en el código.

## Qué no cubre esta auditoría

- Comportamiento en ejecución: nada de lo marcado **(sin probar)** se reprodujo.
- CVE de dependencias (ver A03).
- Permisos reales de los usuarios de MySQL/MariaDB, `db/`, scripts, configuración de despliegue y red.
- El legado y `tests/Andina.Ventas.Paridad`, excluidos a pedido.
