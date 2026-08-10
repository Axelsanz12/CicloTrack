IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Turnos_Estado')
    ALTER TABLE dbo.Turnos DROP CONSTRAINT CK_Turnos_Estado;
GO

ALTER TABLE dbo.Turnos WITH CHECK ADD CONSTRAINT CK_Turnos_Estado CHECK
    (Estado IN (N'Pendiente', N'Espera de confirmación', N'Turnado', N'Entregado'));
GO
