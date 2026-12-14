# Plan actualizado · migración de Comercial Andina

Fecha: 2026-12-12. Para compartir con el grupo del taller.

Este documento explica por qué la migración iba lenta, qué se corrigió en el repositorio y cómo se ejecuta la siguiente sesión para tener funcionando el flujo completo: **entrar → menú → pedido → entrega → factura → imprimir**, comparado contra el legado.

## 1. Dónde estábamos

Después de tres commits solo estaba migrada la **base común** (clientes, productos, precios y `/api/salud`, con 45 pruebas en verde). Pedidos y pantallas tenían spec aprobada y ningún código. Facturas, entregas, login y menú no tenían spec ni inventario del legado.

## 2. Por qué iba lento

No era el modelo. Eran cinco causas que están en el repositorio:

| # | Causa | Qué se veía |
|---|---|---|
| 1 | **Las specs se contradecían** | `base-comun` corregía el doble IVA y el exento; `pedidos` y los escenarios de paridad los replicaban. `pedidos` decía errores 400 y números `PED-00004`; el contrato y `pantallas` decían 422 y `"26"`. `pedidos` afirmaba que el contrato «no existe todavía». Un subagente con specs así no puede terminar en verde. |
| 2 | **Frente demasiado grande** | 32 criterios de pedidos en una sola pasada del `migrador`. |
| 3 | **Piezas anunciadas que no existían** | `CLAUDE.md` mandaba usar `/paridad` y el subagente `verificador-paridad`: ninguno estaba en `.claude/`. El hook `GuardianLegado.cs` existía pero no estaba registrado. Había un permiso para un servidor `playwright` que no está configurado. |
| 4 | **Subagentes mal equipados** | El `migrador` debía «seguir la skill» pero no la tenía cargada. El `explorador-legado` corría en el modelo más pequeño: su primer inventario dijo que el IVA se redondea por línea (los datos muestran lo contrario) y no verificó columnas. |
| 5 | **Todo en serie y con pausas** | Un frente por vez, sin worktrees, y confirmación manual para `dotnet run`, `dotnet ef` y `git add/commit`. |

## 3. Decisiones tomadas

| Tema | Decisión | Consecuencia |
|---|---|---|
| Errores de IVA del legado (doble IVA en Mayorista, exento que paga IVA, descuadre de 1 centavo) | **Replicar** en esta etapa | La paridad da «igual» al centavo en los cuatro casos dorados. Quedan en «Correcciones pendientes» de cada spec. |
| Login | **Contra los usuarios del legado** (`0_users` y `0_security_roles`, solo lectura, clave en MD5) | Un solo usuario para los dos sistemas mientras conviven. El menú se filtra por el rol del legado. |
| Alcance de la próxima sesión | **Flujo feliz completo** (corte 1) | Modificar, cancelar, cotizaciones y concurrencia pasan al corte 2, ya especificado. |

## 4. ¿Sirve `/batch`?

`/batch` divide un cambio en muchas unidades **independientes y parecidas**, lanza un agente por unidad en su propio worktree y cada uno abre un pull request.

Para esta etapa no encaja:

- Los frentes dependen entre sí: no hay factura sin pedido.
- Comparten archivos (`NuevoContextModelSnapshot.cs`, `Program.cs`, el contrato): muchos agentes a la vez chocarían.
- El repositorio no tiene remoto, así que no hay dónde abrir los pull requests.
- Multiplica el gasto.

Sí servirá para el corte 2, que son unidades pequeñas y parecidas (modificar, cancelar, convertir), cuando el repositorio tenga remoto.

Lo que automatiza esta etapa es un comando propio, **`/migrar-todo`**: dos carriles en paralelo y la paridad como juez (sección 6).

## 5. Qué se corrigió

### Herramientas de Claude Code

| Archivo | Cambio | Para qué |
|---|---|---|
| `.claude/settings.json` | Se registró el hook `GuardianLegado` en `PreToolUse` (Edit, Write, Bash, PowerShell) | El legado queda protegido también contra comandos de consola. Probado: bloquea `rm` sobre el legado y tarda 0,4 s por llamada. |
| `.claude/settings.json` | Permisos nuevos: `dotnet run`, `dotnet ef`, `dotnet tool restore`, `git add`, `git commit`, `git worktree`, `git switch`. Se quitó `mcp__playwright`. `git push` y `git merge` siguen pidiendo confirmación | Menos pausas; lo que sale del equipo sigue pidiendo permiso. |
| `.claude/agents/migrador.md` | Carga la skill `migrar-php-net` (`skills:` en el encabezado). Recibe un **corte** (lista de criterios). Se detiene si la spec y el contrato se contradicen. Hace commit al terminar en verde. Carril API y carril Web no se pisan | Pasadas cortas que terminan. |
| `.claude/agents/explorador-legado.md` | Modelo `sonnet`. Debe confirmar tablas y columnas en la base y marcar cada regla como «verificada en datos» o «solo código» | Inventarios en los que se puede confiar. |
| `.claude/agents/verificador-paridad.md` | **Nuevo.** Corre el test de paridad de un frente y devuelve una tabla corta: campo, legado, nuevo, tipo de fallo y causa probable. Solo puede editar `selectores-legado.json` | Era la pieza que `CLAUDE.md` anunciaba. |
| `.claude/commands/paridad.md` | **Nuevo.** `/paridad <pedidos \| facturas \| pantallas>` | Lo mismo. |
| `.claude/commands/migrar-todo.md` | **Nuevo.** Orquesta el corte completo (sección 6) | Un solo comando por sesión. |
| `.claude/commands/migrar-frente.md` | Acepta un corte y el frente `acceso`; parte en tandas de 12 criterios | Regla del tamaño. |
| `.claude/commands/spec-modulo.md` y `plantilla-spec.md` | La spec ya no copia el contrato; con más de 12 criterios lleva columna «Corte» | Evita que vuelva la contradicción. |
| `CLAUDE.md` | Flujo con acceso y cortes, contrato como única fuente, regla de 12 criterios, comandos nuevos, referencia a las reglas de dinero | El contexto que carga cada sesión dice la verdad. |

### Specs y contrato

| Archivo | Cambio |
|---|---|
| `docs/contrato-api.md` | Única fuente de las rutas. Tabla de errores (400, 401, 404, 409, 422). `numero` siempre es texto. Rutas nuevas: `POST /api/sesion`, `POST /api/pedidos/calcular`, `POST /api/pedidos/{numero}/entrega`. Estados del pedido: Pendiente, Entregado, Facturado. Rutas del corte 2 marcadas como propuesta. |
| `specs/base-comun.md` | Decisiones de IVA pasan a **replicar**. Nueva sección «Reglas de dinero» para todos los frentes. CA-04 a CA-06 reescritos; CA-14 a CA-16 nuevos con los casos dorados. |
| `specs/pedidos.md` | Columna «Corte» (corte 1: 19 criterios en dos pasadas). Sin contrato duplicado. Errores 422. CA-33 (calcular sin guardar) y CA-34 (consultas). El redondeo del IVA sobre la suma queda confirmado. |
| `specs/pantallas.md` | Pantalla `/entrar`, `usuario-actual`, `salir`, botón `entregar` (CA-P18) y estado «Entregado». |
| `specs/facturas.md` | **Nueva, aprobada.** 12 criterios y 11 decisiones. |
| `specs/entregas.md` | **Nueva, aprobada.** 7 criterios y 11 decisiones. |
| `specs/acceso.md` | **Nueva, aprobada.** 17 criterios (9 del API y 8 del front) y 14 decisiones. |
| `docs/inventario/facturas.md`, `entregas.md`, `acceso.md` | **Nuevos.** Tres exploraciones del legado en paralelo, de 2 a 3 minutos cada una. |

### Hallazgos de los inventarios

- El legado calcula el IVA **sobre la suma de netos**, no por línea (`tax_algorithm` = 1). Factura 1: 327,11; por línea daría 327,12. El primer inventario lo tenía al revés.
- Facturar **no cambia el pedido** en el legado: no existe un estado «facturado»; se deduce de las cantidades. El sistema nuevo guarda el estado.
- La factura directa crea pedido y entrega con referencia `auto`, sin número.
- El rol «Ventas (taller)» no tiene el permiso de ítems del legado: hay que decidir con qué permiso se ve la lista de productos (A-06 de `specs/acceso.md`).

## 6. Cómo se ejecuta la siguiente sesión

Un solo comando: **`/migrar-todo`**.

Dos carriles a la vez, cada uno en su worktree y con carpetas que no se cruzan. Dentro de un carril los pasos van en orden; cada paso termina con pruebas en verde y un commit.

| Paso | Carril API | Carril Web |
|---|---|---|
| 1 | Base común: ajustar precios e IVA a la spec revisada | Componentes, layout, menú, `IApiVentas` con su doble, Inicio, Clientes, Productos |
| 2 | Pedidos corte 1 y `calcular` | Pedidos, Facturas e impresión |
| 3 | Facturas y entregas | Acceso: `/entrar`, sesión, menú por rol, salir |
| 4 | Acceso: `POST /api/sesion` | |

Después, en serie (comparten puertos y la base `andina_nuevo`):

1. Unir los dos carriles, conectar el front al API real, `dotnet build` y `dotnet test`.
2. Paridad de `pedidos`, luego `facturas`, luego `pantallas`.
3. Si algo sale diferente, la tabla del verificador va a un `migrador` que corrige. Máximo tres vueltas por frente; si sigue en rojo, se detiene y muestra la tabla.

La conversación principal solo orquesta y recibe informes cortos. El trabajo pesado va en subagentes.

## 7. Antes de lanzar `/migrar-todo`

| # | Qué falta | Quién |
|---|---|---|
| 1 | ~~Aprobar las decisiones de las tres specs nuevas~~ Hecho el 2026-12-12: `facturas`, `entregas` y `acceso` están en «Aprobada» | Equipo |
| 2 | **Usuario para la paridad.** En la base del taller, `alumno` está inactivo (`inactive` = 1) y solo `admin` puede entrar. El test de paridad entra al legado como `alumno`, así que hoy fallaría al iniciar. Opciones: activar `alumno` desde la administración de usuarios del legado, o definir `LEGADO_USUARIO` y `LEGADO_CLAVE` con otro usuario. Claude no puede hacerlo: el legado es de solo lectura | Una persona |
| 3 | ~~Hacer commit de estos cambios~~ Hecho el 2026-12-12 en `feature/pruebas` | Equipo |

El punto 2 quedó resuelto el 2026-12-13: la prueba de paridad ya entra al legado.

Entorno comprobado el 2026-12-12: Docker. `LEGADO_URL` = `http://localhost:8080/` responde, las dos cadenas de conexión están definidas y el servidor MCP `legado` contesta.

## 8. Estado del corte 1 (2026-12-12, después de `/migrar-todo`)

### Hecho

| Frente | Criterios del corte 1 |
|---|---|
| Base común | CA-01 a CA-16 (precios e IVA ajustados a la spec revisada) |
| Pedidos | 19 criterios y `POST /api/pedidos/calcular` |
| Entregas | CA-01 a CA-07 |
| Facturas | CA-01 a CA-11 |
| Acceso | CA-01 a CA-17 (API y pantalla) |
| Pantallas | CA-P01 a CA-P18; la parte de navegador de CA-P13 y CA-P16 la comprueba la paridad |

Los dos carriles están unidos en `feature/pruebas`, con el front conectado al API real: **239 pruebas, 239 pasan**. El API arranca contra la base real y responde en salud, clientes, productos, pedidos y facturas.

### Falta

- **Paridad de `pedidos`: VERDE** el 2026-12-13, con los cuatro casos dorados iguales en los dos sistemas.
- **Paridad de `facturas` y `pantallas`: sin ejecutar.**
- El recorrido a mano de la sección 10.

La primera corrida de `pedidos` salió ROJA por un fallo de la propia prueba: escribía la cantidad antes de que el legado respondiera, y el legado facturaba cantidad 1. `LegadoUi.cs` ahora espera a que el legado oculte su indicador de carga.

### Lo que hubo que corregir al unir

| Qué pasó | Arreglo |
|---|---|
| Git no marcó conflictos, pero la solución no compilaba: las carpetas de pruebas `Pedidos` y `Facturas` crean espacios de nombres con el mismo nombre que dos pantallas | Las pruebas de pantallas nombran el componente completo |
| El test de paridad del front no pasaba por `/entrar`, así que todas las pantallas redirigían al ingreso | `NuevoWeb.cs` entra con `LEGADO_USUARIO` y `LEGADO_CLAVE` antes de recorrerlas |
| El mismo test podía tomar `/pedidos/nuevo` como el pedido número «nuevo» | La expresión que lee el número excluye `nuevo` |

Los dos arreglos de `NuevoWeb.cs` compilan, pero **no se han probado**: se verán al correr la paridad de `pantallas`. El de `LegadoUi.cs` quedó probado con la paridad de `pedidos`.

### Por decidir

- Inicio muestra datos de facturas también a quien no tiene esa opción en el menú.
- Resuelto el 2026-12-14: el API devuelve `ivaIncluido` («Precios») y `fechaEntrega` («Entrega»).
- `POST /api/pedidos` sin cliente responde 422 (error de negocio). El contrato se puede leer como 400: conviene aclararlo.
- El API acepta cantidad 0, como el legado; la pantalla la rechaza.

## 9. Riesgos conocidos

| Riesgo | Dónde está anotado |
|---|---|
| Las ventas del sistema nuevo no descuentan stock ni generan asientos en el legado | F-09 de `specs/facturas.md` |
| El legado puede repetir un número que ya usó el sistema nuevo | D-08 de `specs/pedidos.md` |
| Claves en MD5 sin sal y sin bloqueo por intentos | A-02 y A-10 de `specs/acceso.md` |
| El API no exige sesión: confía en el front | «Correcciones pendientes» de `specs/acceso.md` |
| Se cobra de más a mayoristas y exentos (se replica el legado) | «Correcciones pendientes» de `specs/base-comun.md` |
| Dos «Entregar» o «Facturar» a la vez no duplican, pero el segundo responde 500 | Corte 2 (CA-12 de `specs/facturas.md`) |
| Si el legado transforma la clave antes del MD5, una clave con `& < > " '` no coincidiría. Sin verificar | Pendiente de revisar en el legado |

## 10. Cómo se comprueba al final

- `dotnet test Andina.Ventas.slnx` en verde, con una prueba por criterio del corte.
- Las tres paridades con los cuatro escenarios en «igual» y los PDF en `paridad-resultados/impresion/`.
- Recorrido a mano en http://localhost:5290: entrar con un usuario del legado, ver el menú de su rol, crear un pedido, entregarlo, facturarlo, imprimir y salir.
- Una consulta de solo lectura confirma que `fa_legado` no recibió filas del sistema nuevo.

## Lecciones para el taller

1. **Una contradicción entre dos specs cuesta más que cualquier línea de código.** Antes de lanzar agentes, buscar las palabras que se pisan: «corregir» frente a «replicar», códigos de error, formatos.
2. **Una sola fuente por cosa.** El contrato vive en un archivo; las specs lo nombran.
3. **Cortes de 12 criterios o menos.** Un agente termina lo que cabe en una pasada.
4. **Lo que `CLAUDE.md` promete tiene que existir.** Un comando anunciado que no está hace perder turnos enteros.
5. **Los datos mandan sobre la lectura del código.** El inventario que no consultó la base se equivocó en el redondeo del IVA.
6. **Paralelo solo donde las carpetas no se cruzan; la paridad siempre en serie.**
7. **Sin conflictos de git no significa que compile.** Después de unir, compilar y probar antes de dar el paso por bueno.
8. **Un API o un front que ya estaba corriendo muestra la versión anterior** y además bloquea la compilación. Reiniciarlos después de unir.
