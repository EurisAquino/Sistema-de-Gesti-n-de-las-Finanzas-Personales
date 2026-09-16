-- Usuario de la aplicación para desarrollo local.
-- Tiene privilegios sobre las bases de datos con prefijo "finanzas_" (la principal y las de tests de integración).
CREATE USER IF NOT EXISTS 'finanzas_app'@'localhost' IDENTIFIED BY 'Finanzas.Dev.2026';
CREATE USER IF NOT EXISTS 'finanzas_app'@'127.0.0.1' IDENTIFIED BY 'Finanzas.Dev.2026';

GRANT ALL PRIVILEGES ON `finanzas\_%`.* TO 'finanzas_app'@'localhost';
GRANT ALL PRIVILEGES ON `finanzas\_%`.* TO 'finanzas_app'@'127.0.0.1';

FLUSH PRIVILEGES;
