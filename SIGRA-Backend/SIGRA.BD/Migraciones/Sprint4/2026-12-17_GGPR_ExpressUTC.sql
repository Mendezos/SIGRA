-- Las versiones anteriores guardaban UTC o la hora local de Costa Rica.
-- Solo corregir si la creación en auditoría o la recepción de la boleta confirma
-- el desfase de seis horas. Una segunda ejecución deja intactos los valores UTC.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.Gira','FechaInicioCR') IS NULL
    ALTER TABLE dbo.Gira ADD FechaInicioCR AS (CASE WHEN Tipo='Express' THEN CONVERT(DATETIME,FechaInicio AT TIME ZONE 'UTC' AT TIME ZONE 'Central America Standard Time') ELSE FechaInicio END);

UPDATE g
SET FechaInicio=DATEADD(HOUR,6,g.FechaInicio)
FROM dbo.Gira g
OUTER APPLY (
    SELECT MIN(a.Fecha) AS CreacionUTC FROM dbo.Auditoria a
    WHERE a.Modulo='Giras' AND a.Entidad='Gira' AND a.IdEntidad=g.IdGira AND a.Accion='Crear express'
) a
OUTER APPLY (
    SELECT MIN(t.FechaRecepcion) AS RecepcionUTC FROM dbo.GiraCliente gc
    JOIN dbo.Ticket t ON t.IdTicket=gc.IdTicketExpress WHERE gc.IdGira=g.IdGira
) b
WHERE g.Tipo='Express'
  AND (a.CreacionUTC IS NOT NULL OR b.RecepcionUTC IS NOT NULL)
  AND (a.CreacionUTC IS NULL OR ABS(DATEDIFF_BIG(SECOND,DATEADD(HOUR,6,g.FechaInicio),a.CreacionUTC))<=120)
  AND (b.RecepcionUTC IS NULL OR ABS(DATEDIFF_BIG(SECOND,DATEADD(HOUR,6,g.FechaInicio),b.RecepcionUTC))<=120)
  AND (g.FechaFin IS NULL OR g.FechaFin>=DATEADD(HOUR,6,g.FechaInicio));
COMMIT;
