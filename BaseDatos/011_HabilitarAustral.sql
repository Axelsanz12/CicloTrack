-- Ejecutar una sola vez en la base de datos del hosting.
UPDATE dbo.Programas
SET Activo = 1
WHERE Nombre IN (N'Beta', N'Austral');
