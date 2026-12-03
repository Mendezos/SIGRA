-- AIA-001: detalle de una boleta por su número, para el asistente (solo lectura). No devuelve teléfono ni correo del contacto.
-- @IdTecnicoAlcance: cuando viene, solo se ve la boleta si está asignada a ese técnico. Sin filas = no existe o no tiene acceso.
CREATE PROCEDURE [dbo].[sp_AiaLectura_BoletaDetalle]
    @NumeroBoleta BIGINT, @IdTecnicoAlcance INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @NumeroBoleta IS NULL OR @NumeroBoleta < 1 THROW 50001, N'El número de boleta no es válido.', 1;

    SELECT v.NumeroBoleta, v.Empresa, v.Contacto, v.TipoServicio, v.Estado, v.Tecnico, v.RecibidoPor,
           CONVERT(VARCHAR(16), SWITCHOFFSET(v.FechaRecepcion, '-06:00'), 120) AS FechaRecepcion,
           CONVERT(VARCHAR(16), SWITCHOFFSET(v.FechaAsignacion, '-06:00'), 120) AS FechaAsignacion,
           CONVERT(VARCHAR(16), SWITCHOFFSET(v.FechaInicio, '-06:00'), 120) AS FechaInicio,
           CONVERT(VARCHAR(16), SWITCHOFFSET(v.FechaCierre, '-06:00'), 120) AS FechaCierre,
           CONVERT(DECIMAL(10, 1), v.HorasEspera) AS HorasEsperaRepuesto,
           LEFT((SELECT STRING_AGG(CONCAT(te.NumeroSerie, N' (', te.Marca, N' ', te.Modelo, N')'), N'; ')
                 FROM TicketEquipo te WHERE te.IdTicket = v.IdTicket), 400) AS Equipos,
           LEFT(t.DescripcionProblema, 500) AS Problema,
           LEFT(v.Motivo, 300) AS Motivo
    FROM vw_TicketDetalle v
    INNER JOIN Ticket t ON t.IdTicket = v.IdTicket
    WHERE v.Activo = 1 AND v.NumeroBoleta = @NumeroBoleta
      AND (@IdTecnicoAlcance IS NULL OR v.IdTecnicoAsignado = @IdTecnicoAlcance);
END;
