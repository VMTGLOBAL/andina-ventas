## Inventario: frente «acceso» (login, sesión y menú), FrontAccounting 2.4.20

Informe del subagente `explorador-legado` del 2026-12-12. Cada regla dice si se verificó en datos o solo en el código. No se consultó el contenido de la columna `password`.

## Archivos
- `app/access/login.php:38-48`: pantalla de login; bloqueo y mensajes de intentos; `:55-57` título «Authorization timeout».
- `app/access/logout.php:15`: `$page_security='SA_OPEN'`; cierra sesión con `kill_login` (include `session.inc`).
- `app/access/timeout.php:15-31`: login emergente tras caducar la sesión en una llamada AJAX.
- `app/includes/session.inc:16-59` `SessionManager` (cookie, IP/User-Agent, regeneración de id); `:127-131` `kill_login`; `:134-146` `login_fail`; `:177-188` `check_faillog`; `:203-239` `write_login_filelog`; `:243-286` `check_page_security`; `:292-308` `set_page_security`; `:352-363` `login_timeout`; `:398-414` `gc_maxlifetime` y valores por defecto de login; `:533-575` flujo POST de login.
- `app/includes/current_user.inc:61-145` `login()`; `:147-175` `reset_password`; `:177-205` `can_access`; `:207-210` `can_access_page`; `:265-272` `hide_inaccessible_menu_items`; `:426-431` `user_company`; `:643-647` `session_timeout`.
- `app/admin/db/users_db.inc:127-134` `get_user_auth`; `:93-100` `get_user_by_login`; `:138-144` `update_user_visitdate`.
- `app/admin/db/security_db.inc:14-24` `get_security_role` (separa `areas` y `sections` por «;»).
- `app/includes/access_levels.inc:27-57` secciones `SS_*`; `:96-260` `$security_areas` (`SA_*` = código de sección + id).
- `app/applications/customers.php:18-78`: menú de ventas (módulos 0 Transacciones, 1 Consultas, 2 Mantenimiento).
- `app/applications/inventory.php:31-32`: «&Items» con `SA_ITEM`.
- `app/applications/application.php:85-133`: `add_lapp_function` / `add_rapp_function`.
- `app/themes/default/renderer.php:180-218`: render del menú; enlace si `can_access_page`, si no texto atenuado (o nada si `hide_inaccessible_menu_items=1`).
- `app/frontaccounting.php:14-19` carga de aplicaciones; `:50-63` `display()`.
- `app/config.default.php:166` `hide_inaccessible_menu_items=0`; `:170-174` `login_delay=30`, `login_max_attempts=10`.

## Tablas
- `0_users` (lectura en login): `id`, `user_id`, `password` (`varchar(100)`, solo tipo y longitud verificados), `real_name`, `role_id`, `pos`, `email`, `language`, `inactive` (tinyint), `last_visit_date` (el legado la escribe en cada login).
- `0_security_roles` (lectura): `id`, `role`, `description`, `sections` (text, «;»), `areas` (text, «;»), `inactive`.
- `0_sys_prefs`: fila `login_tout` (valor 600 segundos).
- Fichero `app/tmp/faillog.php` (`VARLIB_PATH`, `session.inc:232`): contador de intentos fallidos; no es tabla.

## Reglas de negocio
- R1. La clave se compara como md5 sin sal en SQL: `user_id = ? AND password = md5(?)` (`current_user.inc:79`; `users_db.inc:130-131`). (solo código)
- R2. Un hook puede reemplazar la autenticación (`current_user.inc:76`; `hooks.inc:446`). (solo código)
- R3. Usuario inactivo: `get_user_auth` no mira `inactive`; `login()` lo comprueba después (`current_user.inc:95`) y deja `logged=false`, así que entra en `login_fail`. «alumno» (id 2, rol 11) tiene `inactive=1`: **no puede entrar**. Solo hay un usuario activo (admin, rol 2). (verificada en datos)
- R4. Rol sin sección o área válida: `login()` no guarda un área si su sección no está en `sections` (`current_user.inc:124-127`); si el rol no existe, login devuelve false (`:121-123`). (solo código)
- R5. Bloqueo: tras `login_max_attempts` fallos desde la misma IP, `check_faillog()` bloquea durante `login_delay` segundos (`session.inc:184`). (solo código)
- R6. Caducidad: `login_timeout()` cierra la sesión si pasan más de `login_tout` segundos desde `last_act` (`session.inc:355-361`; `current_user.inc:139-140`). `login_tout` = 600 s: la sesión caduca a los 10 minutos sin actividad. (valor verificado en datos; la llamada, solo código)
- R7. Elección de empresa: el índice de `$db_connections` viene en `company_login_name` (`login.php:110-125`; `session.inc:554`). Sin empresa válida, el login falla. (solo código)
- R8. Permisos: `can_access()`: `SA_OPEN` siempre entra; `SA_DENIED` y vacío no; si no, el código del área debe estar en `role_set`; las áreas de administración del sistema (`SS_SADMIN`) solo para la empresa 0 (`current_user.inc:195-204`). (solo código)
- R9. Código de área = sección + id (`access_levels.inc:27-57`; `:134-156`). El rol 11 «Ventas (taller)» tiene `sections` 512;768;2816;3072;3328;5632;5888;8192;8448;10752;11008;13312;15616;15872;16128. Incluye 3072 (`SS_SALES`) y 8192 (`SS_ITEMS`), pero no 7936 (`SS_ITEMS_C`). (verificada en datos)
- R10. Áreas del rol 11 que importan: 3073 `SA_SALESTRANSVIEW`, 3074 `SA_CUSTOMER`, 3075 `SA_SALESORDER`, 3076 `SA_SALESDELIVERY`, 3077 `SA_SALESINVOICE`, 3080 `SA_SALESPAYMNT`, 3081 `SA_SALESALLOC`, 3082 `SA_SALESQUOTE`. Sin `SA_SALESTYPES` (2817) ni `SA_ITEM` (7937): «Sales T&ypes» y el alta de ítems salen atenuados para este rol. (verificada en datos)
- R11. Página sin permiso: `check_page_security` muestra «The security settings on your account do not permit you to access this function» y corta (`session.inc:268-277`). (solo código)
- R12. Menú: un enlace es visible solo si `can_access_page`; si no, texto atenuado, salvo `hide_inaccessible_menu_items=1`, que lo oculta (`renderer.php:186-216`). (solo código)
- R13. Mapa del menú de ventas (`customers.php`): clientes y sucursales `SA_CUSTOMER` (`:64-66`, página `sales/manage/customers.php:12`); ítems `SA_ITEM` (`inventory.php:31-32`); cotizaciones `SA_SALESQUOTE` (`:19-20`; consulta `:51`); pedidos `SA_SALESORDER` (`:21-22`; consulta `:53`); entregas `SA_SALESDELIVERY` (`:23-24`, `:28-29`, plantillas `:33`); facturas `SA_SALESINVOICE` (`:25-26`, `:30-31`, prepagos `:42-43`). Dentro de `sales_order_entry.php`, `set_page_security` cambia el permiso según el tipo de documento (`sales_order_entry.php:21`, `:31-37`). (solo código)
- R14. Login solo por HTTPS salvo localhost (`login.php:99`; `session.inc:14`). (solo código)
- R15. Tras un login correcto, el idioma y las preferencias del usuario salen de `0_users` (`current_user.inc:87-92`; `:133`). (solo código)

## Cálculos de dinero
No aplica.

## Sospechas
- S1. El contador de fallos usa `$_SESSION['wa_current_user']->user` (`session.inc:181`, `:207`), que solo se fija tras un login correcto (`current_user.inc:134`; parte de 0 en `:35`). Los fallos se guardarían bajo la clave 0 y por IP, no por usuario, aunque el comentario dice «per user IP» (`session.inc:199-202`). Sin probar.
- S2. Valores por defecto contradictorios: `config.default.php:173-174` dice 30 s y 10 intentos; `session.inc:410-414` pone 10 s y 3 intentos si no están definidos. No se sabe cuál aplica en el entorno.
- S3. Mensaje engañoso: usuario inactivo y clave incorrecta muestran el mismo «Incorrect Password» (`session.inc:134-146`, `:566`).
- S4. `login.php:46-47` muestra «Invalid password» cuando `login_attempt>1`, y `check_faillog()` incrementa ese contador en cada renderizado del login (`session.inc:183`; `login.php:38`). Puede salir el aviso sin fallo real. Sin probar.
- S5. MD5 sin sal para la clave y también en el reseteo (`current_user.inc:79`, `:160`; `users_db.inc:130`).
- S6. Las áreas del rol 11 tienen códigos repetidos (3073;3073, 3081;3081…). Inofensivo para `can_access`, pero indica que el guardado no quita duplicados.
