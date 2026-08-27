/*
   Bloqueo de turnos confirmados y contador histórico de returnados por APM/ciclo.
   Ejecutar una sola vez en la base publicada antes de publicar el código.
*/

IF COL_LENGTH(N'dbo.Turnos', N'Bloqueado') IS NULL
BEGIN
    EXEC(N'
        ALTER TABLE dbo.Turnos
            ADD Bloqueado BIT NOT NULL
                CONSTRAINT DF_Turnos_Bloqueado DEFAULT (0);');

    EXEC(N'
        UPDATE dbo.Turnos
        SET Bloqueado = 1
        WHERE Estado = N''Turnado''
           OR FechaTurno IS NOT NULL
           OR NULLIF(LTRIM(RTRIM(FranjaHoraria)), N'''') IS NOT NULL;');
END;

IF COL_LENGTH(N'dbo.CicloApm', N'CantidadReturnados') IS NULL
BEGIN
    EXEC(N'
        ALTER TABLE dbo.CicloApm
            ADD CantidadReturnados INT NOT NULL
                CONSTRAINT DF_CicloApm_CantidadReturnados DEFAULT (0);');
END;
