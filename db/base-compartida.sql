-- Base compartida del sistema nuevo · Comercial Andina
--
-- Ejecútalo conectado como root en DBeaver o HeidiSQL:
--   XAMPP:  127.0.0.1, puerto 3306, root sin clave
--   Docker: 127.0.0.1, puerto 3307, root con clave root (MYSQL_ROOT_PASSWORD de docker-compose.yml del legado)
-- Se puede ejecutar varias veces. Antes, reemplaza <clave-de-andina_app> por la clave que elijas; no la subas al repositorio.
-- La base del legado se llama fa_legado con XAMPP y con Docker; solo cambia el puerto.
--
-- Qué hace:
--   1. Crea andina_nuevo, el esquema propio del sistema nuevo. Los datos del legado no se copian.
--   2. Crea andina_app, el usuario con que corre el sistema nuevo: lee la base del legado y es dueño de andina_nuevo.
--   3. Crea claude_lectura, el usuario del MCP con que Claude consulta el legado: solo puede leer la base del legado.
-- Cada usuario se crea para tres orígenes: localhost y 127.0.0.1 (XAMPP) y '%' (Docker, que se conecta desde su red).

-- 1. Esquema del sistema nuevo
CREATE DATABASE IF NOT EXISTS andina_nuevo CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

-- 2. Usuario del sistema nuevo
CREATE USER IF NOT EXISTS 'andina_app'@'localhost' IDENTIFIED BY '<clave-de-andina_app>';
CREATE USER IF NOT EXISTS 'andina_app'@'127.0.0.1' IDENTIFIED BY '<clave-de-andina_app>';
CREATE USER IF NOT EXISTS 'andina_app'@'%' IDENTIFIED BY '<clave-de-andina_app>';
GRANT SELECT ON fa_legado.* TO 'andina_app'@'localhost', 'andina_app'@'127.0.0.1', 'andina_app'@'%';
GRANT ALL PRIVILEGES ON andina_nuevo.* TO 'andina_app'@'localhost', 'andina_app'@'127.0.0.1', 'andina_app'@'%';

-- 3. Usuario de Claude: solo lectura del legado, nada más
CREATE USER IF NOT EXISTS 'claude_lectura'@'localhost' IDENTIFIED BY 'lectura-local-2026';
CREATE USER IF NOT EXISTS 'claude_lectura'@'127.0.0.1' IDENTIFIED BY 'lectura-local-2026';
CREATE USER IF NOT EXISTS 'claude_lectura'@'%' IDENTIFIED BY 'lectura-local-2026';
GRANT SELECT ON fa_legado.* TO 'claude_lectura'@'localhost', 'claude_lectura'@'127.0.0.1', 'claude_lectura'@'%';

-- 4. Compruébalo tú: abre una conexión nueva con el usuario andina_app y ejecuta estas dos líneas.
--    La primera devuelve cuántos clientes tiene el legado. La segunda tiene que fallar con «UPDATE command denied»:
--    el sistema nuevo no puede escribir en el legado aunque su código lo intente.
-- SELECT COUNT(*) FROM fa_legado.`0_debtors_master`;
-- UPDATE fa_legado.`0_debtors_master` SET name = name;

-- 5. Para empezar de cero el sistema nuevo (borra lo que creó; no toca el legado ni los usuarios):
-- DROP DATABASE andina_nuevo;
-- y vuelve a ejecutar el paso 1.
