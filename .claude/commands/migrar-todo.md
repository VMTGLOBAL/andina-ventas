---
description: Migra el flujo completo en dos carriles paralelos (API y Web) y cierra con la paridad contra el legado
argument-hint: "[corte, por defecto 1]"
disable-model-invocation: true
---

Migra el corte **$ARGUMENTS** (si viene vacío, el 1) de todos los frentes. Tú solo orquestas: no leas código ni specs completas en esta conversación, trabaja con los informes de los subagentes.

## 0. Antes de empezar
- `git status` limpio y rama distinta de `main`. Si no, detente.
- Estas specs existen y dicen «Estado: Aprobada»: `base-comun`, `pedidos`, `facturas`, `entregas`, `acceso`, `pantallas`. Si falta alguna, detente y dime cuál.
- `dotnet build Andina.Ventas.slnx` compila.

## 1. Dos carriles en paralelo
Lanza a la vez dos subagentes `migrador`, cada uno con `isolation: worktree` y en segundo plano. Cada carril recibe sus pasos **de uno en uno**: cuando el migrador de un carril informa que el paso quedó en verde y con commit, le mandas el siguiente con SendMessage (así sigue en su mismo worktree). Si un paso no queda en verde, ese carril se detiene; el otro sigue.

| Paso | Carril API (no toca `src/Andina.Ventas.Web`) | Carril Web (solo `src/Andina.Ventas.Web` y `tests/Andina.Ventas.Pruebas/Pantallas`) |
|---|---|---|
| 1 | `specs/base-comun.md`: ajustar a la spec vigente (criterios de precio e IVA) | `specs/pantallas.md`: componentes de `Components/Ui/`, layout, menú, `IApiVentas` con su doble, Inicio, Clientes y Productos |
| 2 | `specs/pedidos.md`, corte indicado, más `POST /api/pedidos/calcular` | `specs/pantallas.md`: Pedidos (lista, nuevo, detalle), Facturas (lista, detalle) e impresión |
| 3 | `specs/facturas.md` y `specs/entregas.md`, corte indicado | `specs/acceso.md`, parte de pantalla: `/entrar`, sesión, menú por rol, salir |
| 4 | `specs/acceso.md`, parte del API | |

Instrucción de cada paso: «Implementa <spec>, solo los criterios <lista del corte>, siguiendo la skill migrar-php-net. Al terminar en verde haz commit.» Saca la lista de criterios de la columna «Corte» de la spec (en `specs/acceso.md`, de la columna «Parte»: API o Web) con Grep, sin leer la spec entera. Una spec sin esas columnas va completa. Ningún paso lleva más de 12 criterios: si son más, pártelo en dos mensajes.

## 2. Unir
Cuando los dos carriles terminen, une sus ramas en la rama actual (`git merge`, primero API y después Web; pedirá confirmación). Las carpetas son disjuntas: si hay un conflicto, muéstramelo y detente. Después:
- Conecta el `IApiVentas` real del front (HttpClient contra `Api:Url`) si el carril Web dejó solo el doble: delega en un `migrador` sin worktree.
- Aplica las migraciones de `NuevoContext` a `andina_nuevo` si el API no lo hace al arrancar.
- `dotnet build Andina.Ventas.slnx` y `dotnet test Andina.Ventas.slnx` en verde.

## 3. Paridad, en serie
Los tres frentes comparten puertos y la base `andina_nuevo`: nunca en paralelo.
1. Subagente `verificador-paridad` con `pedidos`; luego `facturas`; luego `pantallas`.
2. Si un frente sale ROJO por contrato o diferencia de negocio, pasa la tabla del verificador a un `migrador` (sin worktree): «Corrige estas diferencias de paridad sin cambiar pruebas ni escenarios: <tabla>». Vuelve a verificar. Máximo 3 vueltas por frente.
3. Si sale ROJO por entorno, o sigue rojo tras 3 vueltas, detente y muéstrame la tabla.

## 4. Informe final (menos de 30 líneas)
Por frente: criterios cubiertos, pruebas (total, pasan, fallan) y paridad (VERDE o ROJO con la tabla). Lo que quedó pendiente para el corte siguiente. Las rutas de `paridad-resultados/`. No hagas `push`.
