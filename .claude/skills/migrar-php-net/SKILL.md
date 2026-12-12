---
name: migrar-php-net
description: Procedimiento del equipo para migrar una parte del legado PHP (FrontAccounting) a .NET 10 con arquitectura hexagonal. Úsala al escribir specs de migración, al implementar un frente en este repositorio o cuando haya dudas de cómo traducir un patrón PHP a C#.
---

# Migrar del legado PHP a .NET 10

## Antes de escribir código
- Debe existir la spec del frente en `specs/` con estado **Aprobada**. Si no existe, detente y pide `/spec-modulo`.
- Los casos dorados del frente están en `docs/casos-dorados.md`.

## Pasos
1. Pruebas primero: una prueba por criterio (`CA-xx`) y una por caso dorado.
2. Dominio: entidades y reglas en `Andina.Ventas.Dominio`, sin dependencias.
3. Puerto: interfaz del repositorio en el Dominio (`IRepositorioFacturas`).
4. Adaptador: EF Core en `src/Andina.Ventas.Api/Datos/`. Lo del legado se lee con `LegadoContext` (solo lectura) y lo nuevo se guarda con `NuevoContext` en `andina_nuevo`.
5. Endpoint: Minimal API que traduce HTTP ↔ Dominio y nada más.
6. `dotnet build` y `dotnet test` en verde antes de dar el frente por terminado.

## Traducción de patrones
Para convertir un patrón concreto del legado, consulta [equivalencias.md](equivalencias.md). Léelo solo cuando encuentres un patrón que no sepas traducir.

## Plantilla de spec
Para escribir una spec nueva usa [plantilla-spec.md](plantilla-spec.md).

## Trampas conocidas del legado
Cuando una regla del legado parezca un error, no la corrijas ni la copies en silencio: anótala en la sección «Decisiones» de la spec y pregunta.