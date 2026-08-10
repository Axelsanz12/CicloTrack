IF DB_ID(N'SeguimientoCiclos') IS NULL
BEGIN
    CREATE DATABASE SeguimientoCiclos;
END;
GO

USE SeguimientoCiclos;
GO

IF OBJECT_ID(N'dbo.Programas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Programas
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Programas PRIMARY KEY,
        Nombre NVARCHAR(50) NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Programas_Activo DEFAULT (1),
        CONSTRAINT UQ_Programas_Nombre UNIQUE (Nombre)
    );
END;
GO

IF OBJECT_ID(N'dbo.Ciclos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Ciclos
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ciclos PRIMARY KEY,
        ProgramaId INT NOT NULL,
        Nombre NVARCHAR(100) NOT NULL,
        FechaInicio DATE NOT NULL,
        FechaCierre DATE NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Ciclos_Activo DEFAULT (1),
        FechaCreacion DATETIME2(0) NOT NULL CONSTRAINT DF_Ciclos_FechaCreacion DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_Ciclos_Programas FOREIGN KEY (ProgramaId) REFERENCES dbo.Programas(Id),
        CONSTRAINT UQ_Ciclos_Programa_FechaInicio UNIQUE (ProgramaId, FechaInicio),
        CONSTRAINT CK_Ciclos_Fechas CHECK (FechaCierre >= FechaInicio)
    );

    CREATE INDEX IX_Ciclos_Programa_Activo
        ON dbo.Ciclos (ProgramaId, Activo);
END;
GO

MERGE dbo.Programas AS destino
USING (VALUES
    (N'Beta'),
    (N'Casasco'),
    (N'Austral')
) AS origen (Nombre)
ON destino.Nombre = origen.Nombre
WHEN NOT MATCHED THEN
    INSERT (Nombre, Activo) VALUES (origen.Nombre, 1)
WHEN MATCHED THEN
    UPDATE SET Activo = 1;
GO
