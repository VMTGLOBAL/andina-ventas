---
description: Migra un frente con su spec aprobada usando el subagente migrador
argument-hint: "[base-comun | pedidos | facturas | pantallas | entregas]"
disable-model-invocation: true
---

Migra el frente **$ARGUMENTS**.

1. Comprueba que `specs/$ARGUMENTS.md` existe y dice «Estado: Aprobada». Si no, detente y dímelo.
2. Delega la implementación al subagente `migrador` con esta instrucción: «Implementa specs/$ARGUMENTS.md siguiendo la skill migrar-php-net».
3. Cuando termine, muéstrame su informe tal cual, sin repetir el código.