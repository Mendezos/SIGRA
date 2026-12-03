-- AIA-010 escenarios 1, 3 y 4: historial del agente con filtros (usuario, módulo, tipo de acción, origen, resultado, nivel de confianza
-- y rango de fechas en hora de Costa Rica), de lo más reciente a lo más antiguo y paginado. Cada fila trae el total para la paginación.
-- Si no hay resultados devuelve cero filas (la pantalla muestra el mensaje). La respuesta larga se recorta; el detalle completo está en sp_AiaAccion_Detalle.
CREATE PROCEDURE [dbo].[sp_AiaAccion_Consultar]
    @IdUsuario INT = NULL, @Modulo VARCHAR(30) = NULL, @TipoAccion VARCHAR(30) = NULL, @Origen VARCHAR(10) = NULL,
    @Resultado VARCHAR(20) = NULL, @ConfianzaMin DECIMAL(5, 2) = NULL, @ConfianzaMax DECIMAL(5, 2) = NULL,
    @Desde DATE = NULL, @Hasta DATE = NULL, @Pagina INT = 1, @TamanoPagina INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    IF @Desde IS NOT NULL AND @Hasta IS NOT NULL AND @Desde > @Hasta THROW 50001, N'La fecha inicial no puede ser posterior a la final.', 1;
    IF @ConfianzaMin IS NOT NULL AND @ConfianzaMax IS NOT NULL AND @ConfianzaMin > @ConfianzaMax THROW 50001, N'El nivel de confianza mínimo no puede superar al máximo.', 1;

    SET @TamanoPagina = CASE WHEN @TamanoPagina IS NULL OR @TamanoPagina < 1 THEN 20 WHEN @TamanoPagina > 100 THEN 100 ELSE @TamanoPagina END;
    DECLARE @DesdeUtc DATETIME2 = CASE WHEN @Desde IS NULL THEN NULL ELSE DATEADD(HOUR, 6, CONVERT(DATETIME2, @Desde)) END;
    DECLARE @HastaUtc DATETIME2 = CASE WHEN @Hasta IS NULL THEN NULL ELSE DATEADD(HOUR, 6, DATEADD(DAY, 1, CONVERT(DATETIME2, @Hasta))) END;

    DECLARE @Total INT;
    SELECT @Total = COUNT(*)
    FROM AiaAccion a
    WHERE (@IdUsuario IS NULL OR a.IdUsuario = @IdUsuario)
      AND (@Modulo IS NULL OR a.Modulo = @Modulo)
      AND (@TipoAccion IS NULL OR a.TipoAccion = @TipoAccion)
      AND (@Origen IS NULL OR a.Origen = @Origen)
      AND (@Resultado IS NULL OR a.Resultado = @Resultado)
      AND (@ConfianzaMin IS NULL OR a.Confianza >= @ConfianzaMin)
      AND (@ConfianzaMax IS NULL OR a.Confianza <= @ConfianzaMax)
      AND (@DesdeUtc IS NULL OR a.Fecha >= @DesdeUtc)
      AND (@HastaUtc IS NULL OR a.Fecha < @HastaUtc);

    DECLARE @MaxPagina INT = CASE WHEN @Total = 0 THEN 1 ELSE (@Total + @TamanoPagina - 1) / @TamanoPagina END;
    SET @Pagina = CASE WHEN @Pagina IS NULL OR @Pagina < 1 THEN 1 WHEN @Pagina > @MaxPagina THEN @MaxPagina ELSE @Pagina END;

    SELECT a.IdAccion, a.Fecha, a.IdUsuario, u.Nombre AS Usuario, a.Modulo, a.Origen, a.TipoAccion, a.Entidad, a.IdEntidad,
           a.IdRegla, r.Codigo AS CodigoRegla, a.IdSugerencia, a.Pregunta, LEFT(a.Respuesta, 300) AS RespuestaResumen, a.Confianza,
           a.Resultado, a.Motivo, a.RequiereAprobacion, a.IdUsuarioEscalamiento, e.Nombre AS ResponsableEscalamiento,
           @Total AS Total, @Pagina AS Pagina
    FROM AiaAccion a
    LEFT JOIN Usuario u ON u.IdUsuario = a.IdUsuario
    LEFT JOIN Usuario e ON e.IdUsuario = a.IdUsuarioEscalamiento
    LEFT JOIN AiaRegla r ON r.IdRegla = a.IdRegla
    WHERE (@IdUsuario IS NULL OR a.IdUsuario = @IdUsuario)
      AND (@Modulo IS NULL OR a.Modulo = @Modulo)
      AND (@TipoAccion IS NULL OR a.TipoAccion = @TipoAccion)
      AND (@Origen IS NULL OR a.Origen = @Origen)
      AND (@Resultado IS NULL OR a.Resultado = @Resultado)
      AND (@ConfianzaMin IS NULL OR a.Confianza >= @ConfianzaMin)
      AND (@ConfianzaMax IS NULL OR a.Confianza <= @ConfianzaMax)
      AND (@DesdeUtc IS NULL OR a.Fecha >= @DesdeUtc)
      AND (@HastaUtc IS NULL OR a.Fecha < @HastaUtc)
    ORDER BY a.Fecha DESC, a.IdAccion DESC
    OFFSET (@Pagina - 1) * @TamanoPagina ROWS FETCH NEXT @TamanoPagina ROWS ONLY;
END;
