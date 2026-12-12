---
description: Escribe la spec de un frente de la migración a partir del inventario del explorador
argument-hint: "[pedidos | entregas | facturas | acceso | base-comun]"
disable-model-invocation: true
---

Escribe la spec del frente **$ARGUMENTS** en `specs/$ARGUMENTS.md`.

1. Si no existe `docs/inventario/$ARGUMENTS.md`, pide al subagente `explorador-legado` que explore ese frente y guarda su informe ahí. No leas el legado en esta conversación.
2. Usa la plantilla de la skill `migrar-php-net` (`plantilla-spec.md`).
3. Toma los casos dorados que apliquen de `docs/casos-dorados.md`.
4. Cada sospecha del inventario va a la tabla «Decisiones» con la columna Decisión vacía.
5. El contrato no se copia en la spec: las rutas van en `docs/contrato-api.md` y la spec solo las nombra. Si la spec pasa de 12 criterios, agrega la columna «Corte» y reparte: corte 1 es el flujo feliz que necesita la paridad.
6. Deja el estado en **Borrador** y muéstrame solo la tabla de criterios y la de decisiones para que yo decida.