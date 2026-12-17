# Spec · Acceso (login y menú)

Estado: Aprobada
Fuente: inventario del explorador del 2026-12-12 (`docs/inventario/acceso.md`), `docs/contrato-api.md` y `specs/pantallas.md`

## Qué hace hoy el legado
El usuario entra con usuario, clave y empresa (`app/access/login.php`). La clave se compara como MD5 sin sal (`app/includes/current_user.inc:79`); un usuario inactivo falla igual que una clave mala (`:95`). El rol (`0_security_roles`) trae secciones y áreas separadas por «;»; cada opción del menú pide un área (`SA_SALESORDER`, `SA_SALESINVOICE`…) y se ve como enlace solo si el rol la tiene (`app/themes/default/renderer.php:180-218`). La sesión caduca a los 600 segundos sin actividad (`0_sys_prefs.login_tout`).

## Alcance
- Entra: validar usuario y clave contra `0_users` del legado en solo lectura, calcular el menú según el rol, pantalla de entrada, sesión en el front, salir, y proteger las pantallas.
- Queda fuera: administrar usuarios y roles, cambiar o recuperar la clave, elegir empresa (hay una), bloqueo por intentos fallidos, idioma y preferencias del usuario.
- No se escribe en `fa_legado`: tampoco `last_visit_date`.

## Cómo se reparte
- **API**: `POST /api/sesion` lee `0_users` y `0_security_roles` con `LegadoContext` y responde usuario, nombre, rol y `menu`. La clave se valida contra un hash con sal de `andina_nuevo` (CA-23 a CA-27). No guarda sesión.
- **Web**: `/entrar` es una página de renderizado estático con un formulario (una cookie no se puede emitir desde el circuito interactivo). Llama al API por `IApiVentas`; si responde 200, emite una cookie de autenticación con el usuario, el nombre, el rol y el menú. Las demás pantallas exigen esa cookie.

### Pantalla `/entrar`: diseño elegido
Frame «entrada» de Figma (`6:145`). El detalle está en «Diseño elegido» › «Entrar» de `specs/pantallas.md`.
- Distribución: dos columnas; panel de marca a la izquierda y formulario sin `Tarjeta` a la derecha, con el error debajo del botón.
- Componentes: `Campo` con icono, `Boton` primario a todo el ancho, `Aviso`.
- Títulos y etiquetas: «Entrar», «Usa tu usuario de Comercial Andina.», «Usuario», «Contraseña».
- Botones: «Entrar». «Recordar usuario» y ver la contraseña están dibujados, pero no tienen criterio: no se implementan.
- Errores: el mensaje del API (CA-12), que con credenciales malas es «Usuario o clave incorrectos» (CA-02); sin conexión, «No se pudo conectar con el API».
- Estado vacío: no aplica.

## Menú según el rol
Un área cuenta solo si está en `areas` del rol **y** su sección (el área sin el último byte: `área − área mod 256`) está en `sections`.

| Opción (`menu`) | Área del legado | Código |
|---|---|---|
| `inicio` | Ninguna: cualquier usuario que entra | |
| `clientes` | `SA_CUSTOMER` | 3074 |
| `productos` | `SA_SALESORDER` (ver A-06) | 3075 |
| `pedidos` | `SA_SALESORDER` | 3075 |
| `facturas` | `SA_SALESINVOICE` | 3077 |

Acciones dentro de una pantalla: `entregar` pide `SA_SALESDELIVERY` (3076) y `facturar` pide `SA_SALESINVOICE` (3077). La respuesta de `POST /api/sesion` las trae en `acciones`.

## Criterios de aceptación
| Código | Dado | Cuando | Entonces | Parte |
|---|---|---|---|---|
| CA-01 | Un usuario activo del legado y su clave | `POST /api/sesion` | 200 con `usuario`, `nombre` (`real_name`), `rol`, `menu` y `acciones` | API |
| CA-02 | Un usuario activo y una clave que no es la suya | `POST /api/sesion` | 401 con «Usuario o clave incorrectos» | API |
| CA-03 | Un usuario que no existe | `POST /api/sesion` | 401 con el mismo mensaje | API |
| CA-04 | Un usuario con `inactive` = 1 y su clave correcta | `POST /api/sesion` | 401 con el mismo mensaje | API |
| CA-05 | Un usuario sin hash vigente en `andina_nuevo` (CA-23 y CA-27); la clave guardada en el legado es el MD5 en hexadecimal | Se compara | Coincide si `md5(clave)` es igual al valor de `0_users.password`, sin distinguir mayúsculas en el hexadecimal | API |
| CA-06 | El rol 11 «Ventas (taller)» con sus áreas (3074, 3075, 3076, 3077…) | Se calcula el menú | `menu` = inicio, clientes, productos, pedidos, facturas; `acciones` = entregar, facturar | API |
| CA-07 | Un rol con el área 3077 pero sin la sección 3072 en `sections`, o sin el área 3077 | Se calcula el menú | No trae `facturas` ni la acción `facturar` | API |
| CA-08 | Un usuario cuyo rol no existe o está inactivo | `POST /api/sesion` | 401 con el mismo mensaje | API |
| CA-09 | Cualquier llamada a `POST /api/sesion` | Termina | No se escribe en `fa_legado` | API |
| CA-10 | Nadie ha entrado | Se abre cualquier pantalla, también las de impresión | Redirige a `/entrar` y, al entrar, vuelve a la pantalla pedida | Web |
| CA-11 | La pantalla `/entrar` | Se envían usuario y clave correctos | Se emite la cookie, se abre Inicio y `usuario-actual` muestra el nombre | Web |
| CA-12 | La pantalla `/entrar` | El API responde 401 | Se queda en `/entrar` y muestra el mensaje del API en `error`; la clave no se vuelve a pintar | Web |
| CA-13 | Un usuario cuyo `menu` no trae `facturas` | Ve el menú, o abre `/facturas` escribiendo la dirección | El menú no muestra `menu-facturas`; la dirección muestra «No tienes permiso para esta opción» | Web |
| CA-14 | Un usuario sin la acción `facturar` o `entregar` | Abre el detalle de un pedido | No ve ese botón | Web |
| CA-15 | Un usuario dentro | Pulsa `salir` | Se borra la cookie y vuelve a `/entrar`; la dirección anterior ya no abre | Web |
| CA-16 | Un usuario dentro | Pasan 10 minutos sin actividad | La siguiente pantalla lo manda a `/entrar` | Web |
| CA-17 | La pantalla `/entrar` | Se renderiza | Cada campo tiene su `<label>`, la clave es `type="password"` y el formulario lleva el token antifalsificación | Web |

### Clave del API (aprobado el 2026-12-16)
Salen de llamar al API sin credenciales: dejó leer los clientes, crear pedidos y facturarlos. CA-18 a CA-21 están implementados; CA-22 queda pendiente. Las pruebas están en `tests/Andina.Ventas.Pruebas/Acceso/PruebasClaveApi.cs`.

| Código | Dado | Cuando | Entonces | Parte |
|---|---|---|---|---|
| CA-18 | `Api:Clave` configurada | Llega una petición a cualquier ruta `/api` (también `POST /api/sesion`, y aunque la ruta venga en mayúsculas), salvo `GET /api/salud`, sin el encabezado `X-Api-Key`, con el encabezado vacío o con otro valor | 401 con `{ "error": "No autorizado" }`; no se ejecuta la ruta: no se lee ni se escribe nada. Con el valor de `Api:Clave`, la ruta responde como antes. `GET /api/salud` responde sin encabezado | API |
| CA-19 | Una petición con `X-Api-Key` | Se compara con `Api:Clave` | Se usa `CryptographicOperations.FixedTimeEquals`, sobre el SHA-256 de los dos valores para que tampoco se filtre el largo de la clave. No se usa `==` ni `string.Equals` | API |
| CA-20 | `Api:Clave` no existe, está vacía o tiene solo espacios | Se arranca el API | El API no arranca y el error nombra la configuración que falta, `Api:Clave` | API |
| CA-21 | `Api:Clave` configurada | Se atienden peticiones con la clave correcta, con una incorrecta y sin clave, incluidas las que terminan en error | Ni la clave configurada ni la recibida aparecen en los logs, en el cuerpo de la respuesta ni en sus encabezados | API |
| CA-22 | **Pendiente, sin implementar hoy.** Un usuario del legado con su rol | Usa el API | El API tiene sesión por usuario, permite cada ruta según los permisos del rol y registra quién crea cada pedido y quién lo factura. `X-Api-Key` identifica a la aplicación que llama, no a la persona: no reemplaza a este criterio | API |

### Claves con sal y HTTPS (aprobado el 2026-12-16)
Salen de comprobar que el MD5 de una clave conocida es idéntico al valor de `0_users.password`. Implementados; la tabla es `clave_usuario`. Las pruebas están en `PruebasClavesConSal.cs`, `PruebasClavesFirmadas.cs` y `PruebasHttps.cs`, en `tests/Andina.Ventas.Pruebas/Acceso/`.

| Código | Dado | Cuando | Entonces | Parte |
|---|---|---|---|---|
| CA-23 | Un usuario activo del legado, con rol activo, que todavía no tiene hash en `andina_nuevo` | `POST /api/sesion` con su clave correcta, validada contra el MD5 (CA-05) | 200 como en CA-01, y queda una fila en una tabla nueva de `andina_nuevo` con su `user_id` del legado y un hash de `PasswordHasher` de ASP.NET Core Identity (PBKDF2 con sal). No se guarda la clave ni su MD5, y dos usuarios con la misma clave quedan con hashes distintos. Si responde 401 no se guarda nada. Si falla el guardado del hash, el usuario entra igual y se reintenta en su siguiente login. Dos primeros logins a la vez dejan una sola fila | API |
| CA-24 | Un usuario que ya tiene su hash, y su clave no ha cambiado en el legado (CA-27) | `POST /api/sesion` | Se valida solo contra ese hash: la clave que lo generó da 200 y cualquier otra da 401 con «Usuario o clave incorrectos», aunque su MD5 coincida con `0_users.password`. Si el hash no coincide, no se vuelve a probar con MD5; si la tabla de hashes no se puede leer, no se entra. `inactive` y el rol se siguen leyendo del legado (CA-04 y CA-08) | API |
| CA-25 | Cualquier `POST /api/sesion`: el primero de un usuario, los siguientes y los fallidos | Termina | Contra `fa_legado` solo salen `SELECT`: `0_users.password` no se cambia ni se borra. La única escritura es la de CA-23, en `andina_nuevo` | API |
| CA-26 | El API y la Web, con un puerto HTTPS configurado | Llega una petición, o se emite la cookie `Andina.Sesion` | **Fuera de Development:** los dos usan `UseHttpsRedirection` y `UseHsts`: por http responden 307 hacia https (el API, antes de mirar `X-Api-Key`), por https y con un host que no sea localhost envían `Strict-Transport-Security`, y la cookie sale `Secure`, `HttpOnly` y `SameSite=Lax`. **En Development:** no hay redirección ni HSTS, la cookie sale `HttpOnly` y `SameSite=Lax` sin `Secure`, y se entra por `http://localhost` como hoy | API y Web |
| CA-27 | Un usuario con hash, cuya clave se cambió después en el legado | `POST /api/sesion` | El hash deja de valer y el intento se trata como un primer login: la clave nueva da 200 y reemplaza el hash (CA-23), y la anterior da 401. Para notar el cambio, junto al hash se guarda una huella con sal del valor que tenía `0_users.password`, nunca ese valor | API |
| CA-28 | Alguien que puede escribir en `andina_nuevo` pero no conoce `Claves:Firma` | Inserta una fila en `clave_usuario` con el hash de una clave suya y una huella calculada con lo que hay en la base, o cambia solo el hash de una fila válida | Con su clave no entra: 401. El usuario sigue entrando con su clave real, que reemplaza la fila. Para eso la huella de CA-27 es además una firma: HMAC-SHA256 con `Claves:Firma` sobre el usuario, el valor de `0_users.password` y el hash guardado. Si `Claves:Firma` no existe o tiene menos de 32 caracteres, el API no arranca y el error la nombra. La firma no va en la base ni en el repositorio | API |

## Casos dorados
No aplica: no hay montos. La paridad de `pantallas` entra primero por `/entrar` con el mismo usuario que usa en el legado (`LEGADO_USUARIO` y `LEGADO_CLAVE`).

## Decisiones
Decisiones aprobadas el 2026-12-12.

| Comportamiento del legado | Evidencia | Decisión (replicar o corregir) | Por qué |
|---|---|---|---|
| A-01. Usuarios y roles en `0_users` y `0_security_roles` | `docs/inventario/acceso.md` | Replicar: el sistema nuevo valida contra esas tablas, en solo lectura | Un solo usuario en los dos sistemas mientras conviven, sin migrar datos |
| A-02. Clave en MD5 sin sal (S5) | `app/includes/current_user.inc:79`; `app/admin/db/users_db.inc:130-131` | Corregir en el sistema nuevo (2026-12-16): MD5 solo hasta guardar un hash con sal (CA-23 a CA-27) | El MD5 sigue en `fa_legado`; va en «Correcciones pendientes» |
| A-03. Usuario inactivo y clave incorrecta dan el mismo mensaje (S3) | `app/includes/session.inc:134-146`, `:566` | Replicar, en español: «Usuario o clave incorrectos» | No revela qué usuarios existen |
| A-04. El legado guarda `last_visit_date` en cada login | `app/admin/db/users_db.inc:138-144` | No se hace (CA-09) | No se escribe en `fa_legado` |
| A-05. Un área cuenta solo si su sección está en `sections` (R4) | `app/includes/current_user.inc:124-127` | Replicar (CA-07) | Mismos permisos que en el legado |
| A-06. Productos: en el legado los ítems piden `SA_ITEM`, que el rol «Ventas (taller)» no tiene (R10) | Áreas del rol 11 | Corregir: la lista de productos se muestra con `SA_SALESORDER` | En el sistema nuevo es una lista de precios de solo lectura; quien hace pedidos necesita verla |
| A-07. La opción sin permiso sale atenuada en el menú (R12) | `app/themes/default/renderer.php:186-216` | Corregir: no se muestra (CA-13) | Menú más corto; equivale a `hide_inaccessible_menu_items` = 1 |
| A-08. Página sin permiso: mensaje en inglés (R11) | `app/includes/session.inc:268-277` | Corregir: «No tienes permiso para esta opción» | El sistema nuevo está en español |
| A-09. La sesión caduca a los 600 s sin actividad (R6) | `0_sys_prefs.login_tout` | Replicar (CA-16), con el valor fijo de 10 minutos en la configuración del front | Mismo comportamiento para el usuario |
| A-10. Bloqueo por intentos fallidos, con contador por IP y valores por defecto contradictorios (R5, S1, S2, S4) | `app/includes/session.inc:177-188`, `:410-414`; `app/config.default.php:173-174` | Fuera de alcance en esta etapa | El legado no deja claro qué aplica; va en «Correcciones pendientes» |
| A-11. Elección de empresa (R7) | `app/access/login.php:110-125` | Fuera de alcance | Hay una sola empresa |
| A-12. Login solo por HTTPS salvo localhost (R14) | `app/access/login.php:99` | Replicar fuera de Development (2026-12-16, CA-26) | En Development se sigue entrando por http://localhost |
| A-13. Un hook puede reemplazar la autenticación (R2) | `app/includes/current_user.inc:76` | Fuera de alcance | No hay hooks instalados |
| A-14. Áreas repetidas en el rol (S6) | Rol 11 | Replicar | Sin efecto: se tratan como un conjunto |

## Correcciones pendientes
| Decisión | Fallo o límite | Efecto |
|---|---|---|
| A-02 | Claves en MD5 sin sal en `fa_legado` | `andina_nuevo` ya usa hash con sal, pero una copia de `0_users` sigue permitiendo recuperar claves, hasta que se apague el legado |
| A-10 | Sin bloqueo por intentos fallidos | Se puede probar claves sin límite |
| — | El API no exige sesión: confía en el front, que es quien guarda la cookie | Quien llegue al puerto del API puede usarlo sin entrar. Aceptable en localhost; antes de producción el API debe validar un token |

## Contrato
En `docs/contrato-api.md`, sección «Frente acceso»: `POST /api/sesion`. La respuesta agrega `acciones`, una lista con `entregar` y `facturar` según el rol.

## Entorno
En la base del taller, «alumno» (rol «Ventas (taller)») tiene `inactive` = 1 y el único usuario activo es «admin». Con A-03 y CA-04, «alumno» tampoco entra al sistema nuevo. Para probar con ese rol hay que activarlo en el legado (lo hace una persona, desde la administración de usuarios del legado) o usar otro usuario.
