-- Bases creadas antes de que las cláusulas pasaran a PlantillaContratoVersion conservan la columna PlantillaContrato.Contenido
-- como NOT NULL. El código actual ya no la llena y el alta de plantillas fallaba con un error 500. Se deja opcional (no se borra,
-- para no perder el texto de plantillas viejas). Idempotente: no hace nada si la columna no existe o ya admite nulos.
IF COL_LENGTH('dbo.PlantillaContrato', 'Contenido') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PlantillaContrato') AND name = 'Contenido' AND is_nullable = 0)
    EXEC (N'ALTER TABLE dbo.PlantillaContrato ALTER COLUMN [Contenido] VARCHAR(MAX) NULL');
GO
