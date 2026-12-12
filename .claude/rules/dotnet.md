---
paths:
  - "src/**"
  - "tests/**"
---
# Código .NET 10

- Hexagonal: el Dominio no conoce EF Core, HTTP ni Blazor. Los puertos son interfaces en el Dominio; los adaptadores viven en `src/Andina.Ventas.Api/Datos/`.
- Una regla de negocio por método, con el código de la spec en un comentario de una línea (`// CA-04`).
- Dos contextos de EF Core en `Api/Datos/`: `LegadoContext` (solo lectura, `AsNoTracking`, sin migraciones, `ToTable($"{prefijo}debtors_master")` con el prefijo de `Legado:Prefijo`) y `NuevoContext` (migraciones propias en `andina_nuevo`). Nunca `SaveChanges` sobre `LegadoContext`.
- Paquetes: `Microsoft.EntityFrameworkCore` 9.0.x y `Pomelo.EntityFrameworkCore.MySql` 9.0.0. No uses SQLite ni EF Core 10 (Pomelo aún no lo soporta).
- `tests/Andina.Ventas.Pruebas` no se conecta a la base: usa dobles de los puertos.
- `src/Andina.Ventas.Web` no referencia a `Api` ni a EF Core: habla con el API por `IApiVentas`. Su aspecto lo manda `src/Andina.Ventas.Web/CLAUDE.md`.
- Errores de negocio con un resultado explícito (`Resultado<T>`), no con excepciones.
- Nombres en español, igual que el dominio del legado: Cotizacion, Pedido, NotaEntrega, Factura, Cliente, Producto.
- Cada prueba nombra el criterio que cubre: `CA03_ClienteExento_NoPagaIva`.
- Si una prueba falla, se corrige el código. Una prueba solo cambia si cambia la spec.