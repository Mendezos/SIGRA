-- AIA-001: historial de boletas de un equipo por número de serie (solo lectura). CuentaComoFalla sigue la misma definición que la regla
-- FALLAS_REPETIDAS_SERIE: Reparación o Garantía no canceladas; los mantenimientos y revisiones no cuentan.
-- @IdTecnicoAlcance: cuando viene, solo se ven las boletas asignadas a ese técnico.
CREATE PROCEDURE [dbo].[sp_AiaLectura_EquipoFallas]
    @NumeroSerie NVARCHAR(50), @Dias INT = 365, @IdTecnicoAlcance INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Serie NVARCHAR(50) = UPPER(LTRIM(RTRIM(@NumeroSerie)));
    IF NULLIF(@Serie, N'') IS NULL THROW 50001, N'Falta el número de serie del equipo.', 1;
    SET @Dias = CASE WHEN @Dias IS NULL OR @Dias < 1 THEN 365 WHEN @Dias > 3650 THEN 3650 ELSE @Dias END;

    SELECT TOP (50) v.NumeroBoleta, v.Empresa, v.TipoServicio, v.Estado, v.Tecnico,
           CONVERT(VARCHAR(10), SWITCHOFFSET(v.FechaRecepcion, '-06:00'), 120) AS FechaRecepcion,
           CAST(CASE WHEN v.TipoServicio COLLATE Latin1_General_CI_AI IN (N'Reparacion', N'Garantia') AND v.Estado <> N'Cancelada'
                     THEN 1 ELSE 0 END AS BIT) AS CuentaComoFalla,
           LEFT(te.Problema, 200) AS Problema,
           COUNT(*) OVER () AS TotalCoincidencias
    FROM vw_TicketDetalle v
    INNER JOIN TicketEquipo te ON te.IdTicket = v.IdTicket
    WHERE v.Activo = 1
      AND UPPER(LTRIM(RTRIM(te.NumeroSerie))) = @Serie
      AND v.FechaRecepcion >= DATEADD(DAY, -@Dias, SYSDATETIMEOFFSET())
      AND (@IdTecnicoAlcance IS NULL OR v.IdTecnicoAsignado = @IdTecnicoAlcance)
    ORDER BY v.NumeroBoleta DESC;
END;
