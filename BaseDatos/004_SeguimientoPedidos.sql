USE SeguimientoCiclos;
GO

IF OBJECT_ID(N'dbo.CicloApm', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CicloApm
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CicloApm PRIMARY KEY,
        CicloId INT NOT NULL,
        ApmId INT NOT NULL,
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
        CONSTRAINT FK_CicloApm_Ciclos FOREIGN KEY (CicloId) REFERENCES dbo.Ciclos(Id),
        CONSTRAINT FK_CicloApm_Apm FOREIGN KEY (ApmId) REFERENCES dbo.Apm(Id),
        CONSTRAINT UQ_CicloApm_Ciclo_Cliente UNIQUE (CicloId, ClienteCodigo)
    );
END;
GO

IF OBJECT_ID(N'dbo.Pedidos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Pedidos
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Pedidos PRIMARY KEY,
        CicloId INT NOT NULL,
        CicloApmId INT NOT NULL,
        NumeroPedidoMulti NVARCHAR(30) NOT NULL,
        NumeroInterno NVARCHAR(30) NULL,
        Fecha DATETIME NULL,
        ClienteCodigo NVARCHAR(30) NOT NULL,
        Fantasia NVARCHAR(200) NULL,
        Direccion NVARCHAR(250) NULL,
        Localidad NVARCHAR(150) NULL,
        CodigoPostal NVARCHAR(10) NULL,
        Provincia NVARCHAR(100) NULL,
        FechaPedido DATETIME NULL,
        PedidoNumero NVARCHAR(30) NULL,
        Remito NVARCHAR(50) NULL,
        FechaRemito DATETIME NULL,
        EstadoRemito NVARCHAR(20) NULL,
        CantidadLineas INT NULL,
        NumeroEntrega NVARCHAR(50) NULL,
        FechaOl DATETIME NULL,
        SucursalDestino NVARCHAR(50) NULL,
        FechaEntrega DATETIME NULL,
        EstadoGuia NVARCHAR(20) NULL,
        Observaciones NVARCHAR(500) NULL,
        FechaActualizacion DATETIME2(0) NOT NULL CONSTRAINT DF_Pedidos_FechaActualizacion DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_Pedidos_Ciclos FOREIGN KEY (CicloId) REFERENCES dbo.Ciclos(Id),
        CONSTRAINT FK_Pedidos_CicloApm FOREIGN KEY (CicloApmId) REFERENCES dbo.CicloApm(Id),
        CONSTRAINT UQ_Pedidos_Ciclo_Numero UNIQUE (CicloId, NumeroPedidoMulti)
    );

    CREATE INDEX IX_Pedidos_CicloApm ON dbo.Pedidos (CicloApmId);
END;
GO

IF OBJECT_ID(N'dbo.PedidoDetalles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PedidoDetalles
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PedidoDetalles PRIMARY KEY,
        PedidoId INT NOT NULL,
        Cantidad DECIMAL(18,3) NULL,
        Peso DECIMAL(18,3) NULL,
        Descripcion NVARCHAR(250) NULL,
        CONSTRAINT FK_PedidoDetalles_Pedidos FOREIGN KEY (PedidoId)
            REFERENCES dbo.Pedidos(Id) ON DELETE CASCADE
    );
END;
GO

IF OBJECT_ID(N'dbo.Importaciones', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Importaciones
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Importaciones PRIMARY KEY,
        CicloId INT NOT NULL,
        NombreArchivo NVARCHAR(260) NOT NULL,
        HashSha256 CHAR(64) NOT NULL,
        FechaCarga DATETIME2(0) NOT NULL CONSTRAINT DF_Importaciones_FechaCarga DEFAULT (SYSDATETIME()),
        FilasProcesadas INT NOT NULL,
        PedidosProcesados INT NOT NULL,
        Estado NVARCHAR(30) NOT NULL,
        CONSTRAINT FK_Importaciones_Ciclos FOREIGN KEY (CicloId) REFERENCES dbo.Ciclos(Id)
    );

    CREATE INDEX IX_Importaciones_Ciclo_Fecha
        ON dbo.Importaciones (CicloId, FechaCarga DESC);
END;
GO
