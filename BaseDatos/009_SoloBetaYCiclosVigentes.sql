USE SeguimientoCiclos;
GO

-- Casasco y Austral se conservan para no romper el historial,
-- pero dejan de estar disponibles en toda la aplicación.
UPDATE dbo.Programas
SET Activo = CASE WHEN Nombre = N'Beta' THEN 1 ELSE 0 END;
GO

-- Los ciclos fuera del período permitido se conservan como historial,
-- pero no pueden seguir activos ni aparecer en los selectores operativos.
DECLARE @PrimerDiaMesActual DATE =
    DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);
DECLARE @UltimoDiaAnioActual DATE =
    DATEFROMPARTS(YEAR(GETDATE()), 12, 31);

UPDATE C
SET Activo = 0
FROM dbo.Ciclos C
INNER JOIN dbo.Programas P ON P.Id = C.ProgramaId
WHERE P.Nombre <> N'Beta'
   OR C.FechaInicio < @PrimerDiaMesActual
   OR C.FechaInicio > @UltimoDiaAnioActual;
GO
