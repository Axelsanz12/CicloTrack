-- Ejecutar con la base de datos del hosting ya seleccionada.
IF COL_LENGTH(N'dbo.CicloApm', N'PrioridadManual') IS NULL
BEGIN
    ALTER TABLE dbo.CicloApm ADD PrioridadManual TINYINT NOT NULL
        CONSTRAINT DF_CicloApm_PrioridadManual DEFAULT (0);
END;
GO

IF COL_LENGTH(N'dbo.CicloApm', N'DiaPlanificadoManual') IS NULL
BEGIN
    ALTER TABLE dbo.CicloApm ADD DiaPlanificadoManual INT NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_CicloApm_PrioridadManual'
)
BEGIN
    ALTER TABLE dbo.CicloApm ADD CONSTRAINT CK_CicloApm_PrioridadManual
        CHECK (PrioridadManual BETWEEN 0 AND 100);
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_CicloApm_DiaPlanificadoManual'
)
BEGIN
    ALTER TABLE dbo.CicloApm ADD CONSTRAINT CK_CicloApm_DiaPlanificadoManual
        CHECK (DiaPlanificadoManual IS NULL OR DiaPlanificadoManual BETWEEN 1 AND 365);
END;
GO
