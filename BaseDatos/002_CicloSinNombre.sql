USE SeguimientoCiclos;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.key_constraints
    WHERE name = N'UQ_Ciclos_Programa_Nombre'
      AND parent_object_id = OBJECT_ID(N'dbo.Ciclos')
)
BEGIN
    ALTER TABLE dbo.Ciclos DROP CONSTRAINT UQ_Ciclos_Programa_Nombre;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UQ_Ciclos_Programa_FechaInicio'
      AND object_id = OBJECT_ID(N'dbo.Ciclos')
)
BEGIN
    CREATE UNIQUE INDEX UQ_Ciclos_Programa_FechaInicio
        ON dbo.Ciclos (ProgramaId, FechaInicio);
END;
GO

UPDATE dbo.Ciclos
SET Nombre = CONVERT(char(10), FechaInicio, 23);
GO
