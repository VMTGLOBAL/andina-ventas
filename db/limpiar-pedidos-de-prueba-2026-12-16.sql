-- Borra de andina_nuevo los cuatro pedidos creados al probar el API el 2026-12-16,
-- con sus entregas y facturas. Es de un solo uso: no va en el commit.
--
--   PED-00039  cantidad 0               total 0.00
--   PED-00040  cantidad 0               total 0.00
--   PED-00041  precio manipulado 0.01   total 0.03
--   PED-00042  descuento 100 %          total 0.00   facturado: 001-001-000000059
--
-- Un pedido solo se borra si coinciden su número, su cliente (3) y su total.
-- No toca fa_legado. No toca la tabla numeracion: así ningún número se vuelve a usar.
-- Las líneas no se nombran: se borran en cascada con su documento.
--
-- Se ejecuta por pasos, en la misma pestaña de DBeaver o HeidiSQL, como root o andina_app.

USE andina_nuevo;


-- ─── PASO 1. Ver qué se va a borrar. No cambia nada. ────────────────────────────────────
-- Deben salir 4 filas, y solo PED-00042 con factura 001-001-000000059.
-- Si ves otra cosa, para aquí.

SELECT p.numero AS pedido, p.fecha, p.nombre_cliente, p.total,
       e.numero AS entrega, f.numero AS factura
FROM pedido p
LEFT JOIN entrega e ON e.pedido = p.numero
LEFT JOIN factura f ON f.pedido = p.numero
WHERE p.cliente = '3'
  AND (   (p.numero = 'PED-00039' AND p.total = 0.00)
       OR (p.numero = 'PED-00040' AND p.total = 0.00)
       OR (p.numero = 'PED-00041' AND p.total = 0.03)
       OR (p.numero = 'PED-00042' AND p.total = 0.00))
ORDER BY p.numero;


-- ─── PASO 2. Borrar, dentro de una transacción. Todavía se puede deshacer. ──────────────
-- El orden importa: la factura apunta a la entrega, y las dos apuntan al pedido.

START TRANSACTION;

DELETE FROM factura
WHERE pedido IN (
    SELECT numero FROM pedido
    WHERE cliente = '3'
      AND (   (numero = 'PED-00039' AND total = 0.00)
           OR (numero = 'PED-00040' AND total = 0.00)
           OR (numero = 'PED-00041' AND total = 0.03)
           OR (numero = 'PED-00042' AND total = 0.00)));

DELETE FROM entrega
WHERE pedido IN (
    SELECT numero FROM pedido
    WHERE cliente = '3'
      AND (   (numero = 'PED-00039' AND total = 0.00)
           OR (numero = 'PED-00040' AND total = 0.00)
           OR (numero = 'PED-00041' AND total = 0.03)
           OR (numero = 'PED-00042' AND total = 0.00)));

DELETE FROM pedido
WHERE cliente = '3'
  AND (   (numero = 'PED-00039' AND total = 0.00)
       OR (numero = 'PED-00040' AND total = 0.00)
       OR (numero = 'PED-00041' AND total = 0.03)
       OR (numero = 'PED-00042' AND total = 0.00));

-- Así quedaría. Lo correcto: los cuatro primeros en 0 y PED-00038 en 1.
SELECT
  (SELECT COUNT(*) FROM pedido  WHERE numero IN ('PED-00039','PED-00040','PED-00041','PED-00042')) AS pedidos,
  (SELECT COUNT(*) FROM entrega WHERE pedido IN ('PED-00039','PED-00040','PED-00041','PED-00042')) AS entregas,
  (SELECT COUNT(*) FROM factura WHERE pedido IN ('PED-00039','PED-00040','PED-00041','PED-00042')) AS facturas,
  (SELECT COUNT(*) FROM factura WHERE numero = '001-001-000000059') AS factura_59,
  (SELECT COUNT(*) FROM pedido  WHERE numero = 'PED-00038') AS ped_00038_sigue;


-- ─── PASO 3. Decidir. Quita el "-- " de UNA de las dos líneas y ejecútala. ──────────────
-- Después del COMMIT ya no se puede deshacer.

-- COMMIT;
-- ROLLBACK;
