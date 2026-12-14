---
description: Compara el legado con el sistema nuevo en un frente usando el subagente verificador-paridad
argument-hint: "[pedidos | facturas | pantallas]"
---

Verifica la paridad del frente **$ARGUMENTS** (si viene vacío, `facturas`).

1. Delega en el subagente `verificador-paridad` con esta instrucción: «Corre la paridad del frente $ARGUMENTS y devuelve tu informe».
2. Muéstrame su informe tal cual.
3. Si está en rojo por **entorno**, detente y dime qué variable o servicio revisar. Si es por **contrato** o **diferencia de negocio**, dime qué frente y qué criterio hay que corregir; no corrijas nada sin que te lo pida (salvo que estés dentro de `/migrar-todo`, que tiene su propio bucle).
