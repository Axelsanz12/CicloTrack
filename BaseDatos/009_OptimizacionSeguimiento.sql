/* Indices para que las consultas de seguimiento no recorran detalles de otros ciclos. */
IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_CicloApm_CicloId'
      AND object_id = OBJECT_ID(N'dbo.CicloApm')
)
BEGIN
    CREATE INDEX IX_CicloApm_CicloId ON dbo.CicloApm (CicloId);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_PedidoDetalles_PedidoId'
      AND object_id = OBJECT_ID(N'dbo.PedidoDetalles')
)
BEGIN
    CREATE INDEX IX_PedidoDetalles_PedidoId ON dbo.PedidoDetalles (PedidoId);
END;
GO
