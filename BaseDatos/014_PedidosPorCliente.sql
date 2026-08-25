/*
   Una receta puede contener el mismo NroPed para clientes distintos.
   La identidad operativa pasa a ser: ciclo + pedido + cliente.
   Ejecutar una sola vez en la base publicada, con la base correcta seleccionada.
*/

IF EXISTS
(
    SELECT 1
    FROM sys.key_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.Pedidos')
      AND name = N'UQ_Pedidos_Ciclo_Numero'
)
BEGIN
    ALTER TABLE dbo.Pedidos DROP CONSTRAINT UQ_Pedidos_Ciclo_Numero;
END;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Pedidos')
      AND name = N'UQ_Pedidos_Ciclo_Numero_Cliente'
)
BEGIN
    CREATE UNIQUE INDEX UQ_Pedidos_Ciclo_Numero_Cliente
        ON dbo.Pedidos (CicloId, NumeroPedidoMulti, ClienteCodigo);
END;
