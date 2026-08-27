/* Ejecutar una sola vez en la base publicada. No elimina ni modifica turnos existentes. */
IF OBJECT_ID(N'dbo.TurnoReturnados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TurnoReturnados
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TurnoReturnados PRIMARY KEY,
        CicloId INT NOT NULL,
        CicloApmId INT NOT NULL,
        PedidoId INT NOT NULL,
        ClienteCodigo NVARCHAR(30) NOT NULL,
        Fantasia NVARCHAR(200) NOT NULL,
        Analista NVARCHAR(150) NULL,
        Provincia NVARCHAR(100) NULL,
        Localidad NVARCHAR(150) NULL,
        FrecuenciaEntrega NVARCHAR(100) NULL,
        Remito NVARCHAR(50) NULL,
        NumeroPedido NVARCHAR(30) NULL,
        NumeroEntrega NVARCHAR(50) NULL,
        FechaPlanificada DATE NULL,
        FechaTurnoAnterior DATE NULL,
        FechaTurnoNueva DATE NULL,
        HorarioAnterior NVARCHAR(30) NULL,
        HorarioNuevo NVARCHAR(30) NULL,
        Observacion NVARCHAR(500) NOT NULL,
        NumeroReturnado INT NOT NULL,
        FechaModificacion DATETIME2(0) NOT NULL
            CONSTRAINT DF_TurnoReturnados_Fecha DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_TurnoReturnados_Ciclos FOREIGN KEY (CicloId) REFERENCES dbo.Ciclos(Id),
        CONSTRAINT FK_TurnoReturnados_CicloApm FOREIGN KEY (CicloApmId) REFERENCES dbo.CicloApm(Id),
        CONSTRAINT FK_TurnoReturnados_Pedidos FOREIGN KEY (PedidoId) REFERENCES dbo.Pedidos(Id)
    );

    CREATE INDEX IX_TurnoReturnados_Ciclo_Fecha
        ON dbo.TurnoReturnados (CicloId, FechaModificacion DESC);
END;

/* Permite volver a ejecutar el script si la tabla se creó con una versión anterior. */
IF COL_LENGTH(N'dbo.TurnoReturnados', N'Provincia') IS NULL
    ALTER TABLE dbo.TurnoReturnados ADD Provincia NVARCHAR(100) NULL;

IF COL_LENGTH(N'dbo.TurnoReturnados', N'Localidad') IS NULL
    ALTER TABLE dbo.TurnoReturnados ADD Localidad NVARCHAR(150) NULL;

IF COL_LENGTH(N'dbo.TurnoReturnados', N'FrecuenciaEntrega') IS NULL
    ALTER TABLE dbo.TurnoReturnados ADD FrecuenciaEntrega NVARCHAR(100) NULL;
