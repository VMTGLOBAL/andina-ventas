---
description: Migra un frente (o un corte del frente) con su spec aprobada usando el subagente migrador
argument-hint: "[base-comun | pedidos | facturas | entregas | acceso | pantallas] [corte]"
disable-model-invocation: true
---

Migra el frente **$1**, corte **$2** (si no viene corte y la spec tiene columna «Corte», el 1; si no tiene, la spec completa).

1. Comprueba que `specs/$1.md` existe y dice «Estado: Aprobada». Si no, detente y dímelo.
2. Saca de la spec la lista de criterios del corte. Si pasan de 12, pártelos en tandas de 12 o menos y lanza un `migrador` por tanda, uno después de otro.
3. Delega cada tanda al subagente `migrador` con esta instrucción: «Implementa specs/$1.md, solo los criterios <lista>, siguiendo la skill migrar-php-net».
4. Cuando termine, muéstrame su informe tal cual, sin repetir el código.
