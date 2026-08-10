SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

UPDATE dbo.Ciclos
SET CapacidadDiaria = 18
WHERE CapacidadDiaria <> 18;

DECLARE @Feriados TABLE
(
    Fecha DATE NOT NULL,
    Descripcion NVARCHAR(200) NOT NULL
);

INSERT INTO @Feriados (Fecha, Descripcion)
VALUES
    ('20260101', N'Año Nuevo'),
    ('20260216', N'Carnaval'),
    ('20260217', N'Carnaval'),
    ('20260323', N'Día no laborable con fines turísticos'),
    ('20260324', N'Día Nacional de la Memoria por la Verdad y la Justicia'),
    ('20260402', N'Día del Veterano y de los Caídos en la Guerra de Malvinas'),
    ('20260403', N'Viernes Santo'),
    ('20260501', N'Día del Trabajo'),
    ('20260525', N'Día de la Revolución de Mayo'),
    ('20260615', N'Paso a la Inmortalidad del General Martín Miguel de Güemes'),
    ('20260620', N'Paso a la Inmortalidad del General Manuel Belgrano'),
    ('20260709', N'Día de la Independencia'),
    ('20260710', N'Día no laborable con fines turísticos'),
    ('20260817', N'Paso a la Inmortalidad del General José de San Martín'),
    ('20261012', N'Día del Respeto a la Diversidad Cultural'),
    ('20261123', N'Día de la Soberanía Nacional'),
    ('20261207', N'Día no laborable con fines turísticos'),
    ('20261208', N'Inmaculada Concepción de María'),
    ('20261225', N'Navidad');

MERGE dbo.Feriados AS Destino
USING @Feriados AS Origen
    ON Destino.Fecha = Origen.Fecha
WHEN MATCHED THEN
    UPDATE SET Descripcion = Origen.Descripcion
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Fecha, Descripcion)
    VALUES (Origen.Fecha, Origen.Descripcion);

COMMIT TRANSACTION;
