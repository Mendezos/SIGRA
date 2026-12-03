-- AIA-001: consulta de solo lectura del asistente. Busca boletas de servicio técnico por texto (empresa, número de boleta o serie),
-- estado, fechas, si están abiertas o si no tienen técnico. No modifica datos.
-- @IdTecnicoAlcance: cuando viene, solo se ven las boletas asignadas a ese técnico (igual que el módulo de boletas para el rol Técnico).
-- Devuelve como máximo @Maximo filas (tope 50) y en TotalCoincidencias cuántas hay en total.
CREATE PROCEDURE [dbo].[sp_AiaLectura_Boletas]
    @Texto NVARCHAR(100) = NULL, @Estado NVARCHAR(30) = NULL, @SoloAbiertas BIT = 0, @SoloSinTecnico BIT = 0,
    @Desde DATE = NULL, @Hasta DATE = NULL, @IdTecnicoAlcance INT = NULL, @Maximo INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET @Maximo = CASE WHEN @Maximo IS NULL OR @Maximo < 1 THEN 20 WHEN @Maximo > 50 THEN 50 ELSE @Maximo END;
    SET @Texto = NULLIF(LTRIM(RTRIM(@Texto)), N'');
    SET @Estado = NULLIF(LTRIM(RTRIM(@Estado)), N'');
    IF @Estado IS NOT NULL AND @Estado NOT IN (N'Creada', N'Asignada', N'En proceso', N'Cerrada', N'Cancelada')
        THROW 50001, N'El estado de la boleta no es válido.', 1;
    IF @Desde IS NOT NULL AND @Hasta IS NOT NULL AND @Desde > @Hasta
        THROW 50001, N'La fecha inicial no puede ser posterior a la final.', 1;

    SELECT TOP (@Maximo) v.NumeroBoleta, v.Empresa, v.TipoServicio, v.Estado, v.Tecnico,
           CONVERT(VARCHAR(10), SWITCHOFFSET(v.FechaRecepcion, '-06:00'), 120) AS FechaRecepcion,
           LEFT((SELECT STRING_AGG(CONCAT(te.NumeroSerie, N' (', te.Marca, N' ', te.Modelo, N')'), N'; ')
                 FROM TicketEquipo te WHERE te.IdTicket = v.IdTicket), 300) AS Equipos,
           LEFT(t.DescripcionProblema, 200) AS Problema,
           COUNT(*) OVER () AS TotalCoincidencias
    FROM vw_TicketDetalle v
    INNER JOIN Ticket t ON t.IdTicket = v.IdTicket
    WHERE v.Activo = 1
      AND (@IdTecnicoAlcance IS NULL OR v.IdTecnicoAsignado = @IdTecnicoAlcance)
      AND (@Estado IS NULL OR v.Estado = @Estado)
      AND (@SoloAbiertas = 0 OR v.Estado IN (N'Creada', N'Asignada', N'En proceso'))
      AND (@SoloSinTecnico = 0 OR (v.IdTecnicoAsignado IS NULL AND v.Estado IN (N'Creada', N'En proceso')))
      AND (@Desde IS NULL OR CONVERT(DATE, SWITCHOFFSET(v.FechaRecepcion, '-06:00')) >= @Desde)
      AND (@Hasta IS NULL OR CONVERT(DATE, SWITCHOFFSET(v.FechaRecepcion, '-06:00')) <= @Hasta)
      AND (@Texto IS NULL OR CHARINDEX(@Texto, v.Empresa) > 0
           OR CHARINDEX(@Texto, CONVERT(NVARCHAR(20), v.NumeroBoleta)) > 0
           OR EXISTS (SELECT 1 FROM TicketEquipo te WHERE te.IdTicket = v.IdTicket AND CHARINDEX(@Texto, te.NumeroSerie) > 0))
    ORDER BY v.NumeroBoleta DESC;
END;
