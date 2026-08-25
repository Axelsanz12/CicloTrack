/*
  Ejecutar una sola vez en la base publicada.
  Refuerza reglas que la aplicación ya valida, para que también se cumplan
  si alguien ejecuta SQL directamente o aparece un error de programación.
*/

CREATE OR ALTER TRIGGER dbo.TR_CicloApm_ProgramaConsistente
ON dbo.CicloApm
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS
    (
        SELECT 1
        FROM inserted I
        INNER JOIN dbo.Ciclos C ON C.Id = I.CicloId
        INNER JOIN dbo.Apm A ON A.Id = I.ApmId
        WHERE C.ProgramaId <> A.ProgramaId
    )
    BEGIN
        RAISERROR('El APM debe pertenecer al mismo programa que el ciclo.', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END;
END;
GO

CREATE OR ALTER TRIGGER dbo.TR_Pedidos_CicloConsistente
ON dbo.Pedidos
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS
    (
        SELECT 1
        FROM inserted I
        INNER JOIN dbo.CicloApm CA ON CA.Id = I.CicloApmId
        WHERE CA.CicloId <> I.CicloId
    )
    BEGIN
        RAISERROR('El pedido debe pertenecer al mismo ciclo que su APM.', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END;
END;
GO

/* Vista de solo consulta: base maestra activa de Beta. */
CREATE OR ALTER VIEW dbo.vw_BaseBetaActiva
AS
    SELECT A.Id,
           A.ClienteCodigo,
           A.Fantasia,
           A.CodigoPostal,
           A.Provincia,
           A.Localidad,
           A.TiempoEntregaHoras AS SlaHoras,
           A.FrecuenciaEntrega,
           A.Analista,
           A.DiaPreparacion
    FROM dbo.Apm A
    INNER JOIN dbo.Programas P ON P.Id = A.ProgramaId
    WHERE P.Nombre = N'Beta'
      AND A.Activo = 1;
GO
