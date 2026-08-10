USE SeguimientoCiclos;
GO

IF COL_LENGTH(N'dbo.Ciclos', N'CapacidadDiaria') IS NULL
BEGIN
    ALTER TABLE dbo.Ciclos ADD CapacidadDiaria INT NOT NULL
        CONSTRAINT DF_Ciclos_CapacidadDiaria DEFAULT (18);
END;
GO

IF COL_LENGTH(N'dbo.Ciclos', N'FechaPlanificacion') IS NULL
BEGIN
    ALTER TABLE dbo.Ciclos ADD FechaPlanificacion DATETIME2(0) NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Ciclos_CapacidadDiaria'
)
BEGIN
    ALTER TABLE dbo.Ciclos ADD CONSTRAINT CK_Ciclos_CapacidadDiaria
        CHECK (CapacidadDiaria BETWEEN 1 AND 200);
END;
GO

IF COL_LENGTH(N'dbo.Pedidos', N'OrdenPlanificacion') IS NULL
BEGIN
    ALTER TABLE dbo.Pedidos ADD OrdenPlanificacion INT NULL;
    ALTER TABLE dbo.Pedidos ADD DiaPlanificado INT NULL;
    ALTER TABLE dbo.Pedidos ADD FechaPlanificada DATE NULL;
END;
GO

IF OBJECT_ID(N'dbo.Feriados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Feriados
    (
        Fecha DATE NOT NULL CONSTRAINT PK_Feriados PRIMARY KEY,
        Descripcion NVARCHAR(150) NOT NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.PlanificacionHistorial', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PlanificacionHistorial
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PlanificacionHistorial PRIMARY KEY,
        CicloId INT NOT NULL,
        Fecha DATETIME2(0) NOT NULL
            CONSTRAINT DF_PlanificacionHistorial_Fecha DEFAULT (SYSDATETIME()),
        Usuario NVARCHAR(150) NOT NULL,
        CapacidadDiaria INT NOT NULL,
        PedidosPlanificados INT NOT NULL,
        Motivo NVARCHAR(50) NOT NULL,
        CONSTRAINT FK_PlanificacionHistorial_Ciclos
            FOREIGN KEY (CicloId) REFERENCES dbo.Ciclos(Id) ON DELETE CASCADE
    );
END;
GO

IF OBJECT_ID(N'dbo.CiclosEliminadosAuditoria', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CiclosEliminadosAuditoria
    (
        Id INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_CiclosEliminadosAuditoria PRIMARY KEY,
        CicloIdOriginal INT NOT NULL,
        ProgramaId INT NOT NULL,
        Nombre NVARCHAR(100) NOT NULL,
        FechaInicio DATE NOT NULL,
        FechaCierre DATE NOT NULL,
        PedidosEliminados INT NOT NULL,
        Usuario NVARCHAR(150) NOT NULL,
        FechaEliminacion DATETIME2(0) NOT NULL
            CONSTRAINT DF_CiclosEliminadosAuditoria_Fecha DEFAULT (SYSDATETIME())
    );
END;
GO
