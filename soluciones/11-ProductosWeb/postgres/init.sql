-- Segunda base de datos del compose (ejemplo 11).
-- El contenedor de PostgreSQL solo crea la que dice POSTGRES_DB
-- (productos_mvc); este script entra en /docker-entrypoint-initdb.d/
-- y se ejecuta una sola vez, cuando el volumen está vacío, antes de
-- aceptar la primera conexión.
CREATE DATABASE productos_rp;
