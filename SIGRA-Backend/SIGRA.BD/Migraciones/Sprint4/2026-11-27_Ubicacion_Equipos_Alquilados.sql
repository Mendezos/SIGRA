-- Corrige los equipos que ya estaban asignados a un contrato y seguían figurando en bodega.
UPDATE e SET Ubicacion = LEFT(cl.Empresa, 150)
FROM dbo.Equipo e
INNER JOIN dbo.ContratoEquipo ce ON ce.IdEquipo = e.IdEquipo AND ce.FechaDevolucion IS NULL
INNER JOIN dbo.Contrato c ON c.IdContrato = ce.IdContrato AND c.Estado IN ('Activo', 'Renovado', 'Vencido')
INNER JOIN dbo.Cliente cl ON cl.IdCliente = c.IdCliente
WHERE e.Ubicacion IS NULL OR e.Ubicacion LIKE 'Bodega%';
GO
