# Siguientes pasos · taller de migración Comercial Andina

Ustedes llegaron hasta el punto en que la migración se trababa. Con este kit van a conducir la sesión que sigue: **entrar → menú → pedido → entrega → factura → imprimir**, comparado contra el legado.

El kit trae las instrucciones corregidas, no el código. El código lo genera su propia sesión.

## 0. Por qué se trababa

| Qué pasaba | Cómo lo corrige el kit |
|---|---|
| Las specs se contradecían entre sí y con el contrato | Una sola fuente por cosa: `docs/contrato-api.md` y specs revisadas |
| Un `migrador` recibía 32 criterios de una vez | Tandas de 12 criterios o menos |
| `CLAUDE.md` anunciaba `/paridad` y un verificador que no existían | Ya existen |
| Faltaban las specs de facturas, entregas y acceso | Están aprobadas, con sus inventarios |
| Todo en serie y confirmando cada comando | `/migrar-todo` con dos carriles en paralelo y más permisos aprobados |

El detalle está en las secciones 1 a 6 de `docs/plan-actualizado.md`. La sección 8 de ese documento describe la corrida del instructor, **no** el estado de su repositorio.

## 1. Guarden lo que tengan

Cierren Claude Code y cualquier terminal donde esté corriendo el API o el Web. Luego, en la raíz de `andina-ventas`:

```powershell
git status
git switch -c respaldo-mi-avance
git add -A
git commit -m "Respaldo antes del kit"
```

Si no hay nada que guardar, el último comando lo dirá; sigan. No hagan `push` de esta rama.

Partan de una rama limpia desde el commit «Inicio de migración»:

```powershell
git log --oneline
git switch -c feature/corte-1 <hash de «Inicio de migración»>
```

## 2. Apliquen el kit

Descompriman `kit-corregido-taller.zip` **en la raíz de `andina-ventas`**, reemplazando los archivos.

```powershell
Expand-Archive -Path <ruta>\kit-corregido-taller.zip -DestinationPath . -Force
git add -A
git commit -m "Aplica el kit corregido del taller"
```

No trae `.mcp.json` ni `db/`: usen los que ya tienen.

## 3. Preparen el entorno

Hagan esta lista completa antes de lanzar nada. Los pasos con Docker son los del taller.

**Base de datos**
- El legado abre en http://localhost:8080/.
- Ya ejecutaron `db/base-compartida.sql` como `root` (crea `andina_app`, `claude_lectura` y `andina_nuevo`).

**Variables de usuario** (una sola vez; después cierren y abran la terminal):

```powershell
$clave = Read-Host 'Clave de andina_app'
$base = "Server=127.0.0.1;Port=3307;User=andina_app;Password=$clave;AllowPublicKeyRetrieval=true;SslMode=None"
[Environment]::SetEnvironmentVariable('ConnectionStrings__Legado', "$base;Database=fa_legado", 'User')
[Environment]::SetEnvironmentVariable('ConnectionStrings__Nuevo', "$base;Database=andina_nuevo", 'User')
[Environment]::SetEnvironmentVariable('LEGADO_URL', 'http://localhost:8080/', 'User')
```

Si tienen la variable `LEGADO_DSN`, bórrenla o que apunte a `127.0.0.1:3307/fa_legado`. Con XAMPP son las mismas dos cadenas, con el puerto 3306: la clave no está en `appsettings.json`.

**Usuario del legado para la paridad.** `alumno` viene inactivo y, en la base que revisamos, con otra clave:
1. Entren al legado con `admin` y abran http://localhost:8080/admin/users.php (con XAMPP, http://localhost/fa-legado-ventas/app/admin/users.php).
2. Marquen **Show also Inactive** (debajo de la lista).
3. En la fila de `alumno`, desmarquen la casilla de inactivo.
4. Editen `alumno`, pongan la clave `Alumno-Local-2026` y guarden.

**Máquina**
- Los puertos 5280 y 5290 están libres (ningún API ni Web abierto).
- Cierren programas pesados. Si falta memoria, Claude Code detiene los procesos en segundo plano.
- `dotnet build Andina.Ventas.slnx` compila.

## 4. Lancen la sesión

```powershell
claude --add-dir <ruta>\fa-legado-ventas
```

Dentro de Claude Code:

1. `/mcp`: el servidor `legado` debe aparecer conectado.
2. `/migrar-todo`

## 5. Mientras corre: su trabajo es conducir

La conversación principal solo orquesta; el código lo escriben los subagentes en sus worktrees. Como referencia, en la corrida del instructor cada carril sumó unos 20 minutos de trabajo, en paralelo.

| Hagan | No hagan |
|---|---|
| Lean el informe corto de cada paso: criterios, pruebas y commit | Pedir a la conversación principal que lea el código |
| Revisen las contradicciones que reporten entre spec y contrato. Si es real, se corrige la spec antes de seguir | Dejar que el código decida una regla de negocio |
| Aprueben el `git merge` cuando lo pida | Aprobar un `push` |
| Comprueben que cada criterio tiene su prueba (`CA-03` → `CA03_…`) | Aceptar una prueba cambiada para que pase |
| Anoten las dudas para la sección 8 | Levantar el API o el Web mientras compila o corre la paridad |

## 6. Si algo se traba

| Síntoma | Qué hacer |
|---|---|
| Tras unir, error `CS0118: 'Pedidos' es espacio de nombres pero se usa como tipo` | Pidan: «Califica con su espacio de nombres los componentes que chocan con carpetas de pruebas, sin cambiar lo que comprueban». Nos pasó: git no marcó conflicto, pero no compilaba |
| La compilación dice que un archivo está bloqueado por `Andina.Ventas.Api` o `.Web` | Hay uno corriendo. Deténganlo con Ctrl+C y vuelvan a compilar |
| El front se ve como antes | Lo mismo: reinicien el API y el Web |
| Claude Code deniega un comando | Léanlo. Si están de acuerdo, ejecútenlo ustedes con `!` delante (por ejemplo `! dotnet build Andina.Ventas.slnx`) y díganle que continúe |
| El API no arranca porque una tabla ya existe | Restos de un intento anterior. Como `root`: `DROP DATABASE andina_nuevo;` y vuelvan a ejecutar `db/base-compartida.sql`. Borra lo creado en el sistema nuevo; `fa_legado` no se toca |
| La paridad sale ROJA y el legado muestra importes mucho menores, como si cada línea tuviera cantidad 1 | La prueba escribía la cantidad antes de que el legado respondiera. El kit ya trae `LegadoUi.cs` corregido: comprueben que lo aplicaron |
| La paridad no puede entrar al legado | Repasen el usuario `alumno` (sección 3) |
| La paridad sale ROJA por entorno | Revisen Docker, las variables y los puertos. No pidan cambios de código |
| Un carril se detiene sin quedar en verde | El otro sigue. Lean su informe y pidan reintentar ese paso |
| La sesión se corta | Los commits quedan en los worktrees. Pidan: «Revisa los commits de los worktrees y continúa /migrar-todo desde el paso que falta» |

## 7. Cómo saben que terminaron

1. `dotnet test Andina.Ventas.slnx` en verde.
2. Paridad de `pedidos`, `facturas` y `pantallas` con los cuatro casos dorados en «igual».
3. PDF de pedido y factura en `paridad-resultados/impresion/`.
4. Recorrido a mano en http://localhost:5290:

```powershell
dotnet run --project src/Andina.Ventas.Api --urls http://localhost:5280
dotnet run --project src/Andina.Ventas.Web --urls http://localhost:5290   # en otra terminal
```

   Entrar con `alumno`, ver su menú, crear un pedido, entregarlo, facturarlo, imprimir y salir.

**Aviso.** En la corrida del instructor las pruebas quedaron en verde (239 de 239; su número puede variar) y la paridad de `pedidos` salió **VERDE** en los cuatro casos. Las de `facturas` y `pantallas` **no se han ejecutado**, así que el paso de ingreso añadido a `NuevoWeb.cs` sigue sin probar. Si aparecen diferencias, anótenlas: son parte del ejercicio.

Para ver el navegador mientras corre una paridad: `dotnet test tests/Andina.Ventas.Paridad -e PARIDAD_FRENTE=pantallas -e PARIDAD_VISIBLE=1`. No la lancen mientras `/migrar-todo` esté trabajando.

## 8. Para conversar al final

- ¿Qué habrían tardado en detectar sin la paridad como juez?
- El sistema nuevo replica que se cobre de más a mayoristas y exentos. ¿Cuándo y quién decide corregirlo?
- Inicio muestra datos de facturas a quien no tiene esa opción en el menú. ¿Es un error?
- El diseño pedía «Entrega» y «Precios» en los detalles y el API no los devolvía. Se amplió el contrato (`ivaIncluido` y `fechaEntrega`). ¿Habrían cambiado el contrato o la spec?
- ¿Qué revisarían ustedes antes de confiar en una unión de dos carriles?

## Después del corte 1

Corte 2: cotizaciones, modificar, cancelar, convertir y concurrencia. Ya está marcado en la columna «Corte» de las specs. Hagan `/clear` antes de empezarlo.
