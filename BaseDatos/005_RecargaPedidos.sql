USE SeguimientoCiclos;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.key_constraints
    WHERE name = N'UQ_Importaciones_Ciclo_Hash'
      AND parent_object_id = OBJECT_ID(N'dbo.Importaciones')
)
BEGIN
    ALTER TABLE dbo.Importaciones
        DROP CONSTRAINT UQ_Importaciones_Ciclo_Hash;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Importaciones_Ciclo_Fecha'
      AND object_id = OBJECT_ID(N'dbo.Importaciones')
)
BEGIN
    CREATE INDEX IX_Importaciones_Ciclo_Fecha
        ON dbo.Importaciones (CicloId, FechaCarga DESC);
END;
GO
