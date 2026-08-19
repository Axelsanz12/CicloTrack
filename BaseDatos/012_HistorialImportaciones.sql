USE SeguimientoCiclos;
GO

IF COL_LENGTH(N'dbo.Importaciones', N'Usuario') IS NULL
BEGIN
    ALTER TABLE dbo.Importaciones ADD Usuario NVARCHAR(150) NULL;
END;
GO
