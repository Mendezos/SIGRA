-- La ubicación del equipo acompaña su asignación: al alquilarse queda con el cliente y al devolverse vuelve a bodega.
CREATE TRIGGER [dbo].[trg_ContratoEquipo_Ubicacion] ON [dbo].[ContratoEquipo]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE e SET Ubicacion = LEFT(cl.Empresa, 150)
    FROM Equipo e
    INNER JOIN inserted i ON i.IdEquipo = e.IdEquipo AND i.FechaDevolucion IS NULL
    INNER JOIN Contrato c ON c.IdContrato = i.IdContrato
    INNER JOIN Cliente cl ON cl.IdCliente = c.IdCliente;

    UPDATE e SET Ubicacion = N'Bodega San José'
    FROM Equipo e
    INNER JOIN inserted i ON i.IdEquipo = e.IdEquipo AND i.FechaDevolucion IS NOT NULL
    WHERE ISNULL(e.Propietario, '') <> 'Cliente'
      AND NOT EXISTS (SELECT 1 FROM ContratoEquipo ce WHERE ce.IdEquipo = e.IdEquipo AND ce.FechaDevolucion IS NULL);
END
