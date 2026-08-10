USE SeguimientoCiclos;
GO

IF OBJECT_ID(N'dbo.Apm', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Apm
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Apm PRIMARY KEY,
        ProgramaId INT NOT NULL,
        DiaPreparacion INT NOT NULL,
        ZonaPais NVARCHAR(50) NULL,
        CodigoPostal NVARCHAR(10) NOT NULL,
        ZonaAmba NVARCHAR(50) NULL,
        Provincia NVARCHAR(100) NULL,
        Localidad NVARCHAR(150) NULL,
        ClienteCodigo NVARCHAR(30) NOT NULL,
        Fantasia NVARCHAR(200) NOT NULL,
        SucursalDestino NVARCHAR(100) NULL,
        TiempoEntregaHoras INT NOT NULL,
        FrecuenciaEntrega NVARCHAR(250) NULL,
        Analista NVARCHAR(150) NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Apm_Activo DEFAULT (1),
        FechaCreacion DATETIME2(0) NOT NULL CONSTRAINT DF_Apm_FechaCreacion DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_Apm_Programas FOREIGN KEY (ProgramaId) REFERENCES dbo.Programas(Id),
        CONSTRAINT UQ_Apm_Programa_Cliente UNIQUE (ProgramaId, ClienteCodigo),
        CONSTRAINT CK_Apm_DiaPreparacion CHECK (DiaPreparacion BETWEEN 1 AND 31),
        CONSTRAINT CK_Apm_TiempoEntrega CHECK (TiempoEntregaHoras >= 0)
    );

    CREATE INDEX IX_Apm_Programa_Activo
        ON dbo.Apm (ProgramaId, Activo);
END;
GO
