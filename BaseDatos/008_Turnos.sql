SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.Turnos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Turnos
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Turnos PRIMARY KEY,
        PedidoId INT NOT NULL,
        FechaTurno DATE NULL,
        FranjaHoraria NVARCHAR(30) NULL,
        Estado NVARCHAR(30) NOT NULL
            CONSTRAINT DF_Turnos_Estado DEFAULT (N'Pendiente'),
        FechaActualizacion DATETIME2(0) NOT NULL
            CONSTRAINT DF_Turnos_FechaActualizacion DEFAULT (SYSDATETIME()),
        CONSTRAINT UQ_Turnos_Pedido UNIQUE (PedidoId),
        CONSTRAINT FK_Turnos_Pedidos FOREIGN KEY (PedidoId)
            REFERENCES dbo.Pedidos(Id) ON DELETE CASCADE,
        CONSTRAINT CK_Turnos_Estado CHECK
            (Estado IN (N'Pendiente', N'Espera de confirmación', N'Turnado'))
    );

    CREATE INDEX IX_Turnos_Estado_Fecha
        ON dbo.Turnos (Estado, FechaTurno);
END;
