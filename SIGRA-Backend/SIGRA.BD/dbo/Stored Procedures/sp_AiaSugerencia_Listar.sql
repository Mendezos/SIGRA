-- Lista sugerencias y avisos del agente, paginado y de lo más reciente a lo más antiguo; cada fila trae el total.
-- Sirve para las pantallas de cada rol (con @IdUsuarioDestino o @Entidad/@IdEntidad) y para AIA-009 escenario 1: con @SoloParaRevisar = 1
-- muestra lo que el administrador aún no revisó y que fue rechazado, corregido por la persona, o tiene confianza menor al umbral
-- (el umbralConfianza de la regla ASISTENTE_GENERAL; 70 si no existe). Las clasificaciones y asignaciones de boletas usan en cambio el
-- umbral de CLASIFICACION_TICKET (AIA-003), que el administrador configura aparte.
CREATE PROCEDURE [dbo].[sp_AiaSugerencia_Listar]
    @Estado VARCHAR(12) = NULL, @Tipo VARCHAR(30) = NULL, @Modulo VARCHAR(30) = NULL, @Entidad VARCHAR(30) = NULL, @IdEntidad INT = NULL,
    @IdUsuarioDestino INT = NULL, @RevisionEstado VARCHAR(12) = NULL, @SoloParaRevisar BIT = 0,
    @Pagina INT = 1, @TamanoPagina INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET @TamanoPagina = CASE WHEN @TamanoPagina IS NULL OR @TamanoPagina < 1 THEN 20 WHEN @TamanoPagina > 100 THEN 100 ELSE @TamanoPagina END;
    DECLARE @Umbral DECIMAL(18, 4) = ISNULL((SELECT TOP 1 TRY_CONVERT(DECIMAL(18, 4), JSON_VALUE(ParametrosJson, '$.umbralConfianza'))
                                             FROM AiaRegla WHERE Codigo = 'ASISTENTE_GENERAL'), 70);

    DECLARE @UmbralClasificacion DECIMAL(18, 4) = ISNULL((SELECT TOP 1 TRY_CONVERT(DECIMAL(18, 4), JSON_VALUE(ParametrosJson, '$.umbralConfianza'))
                                                          FROM AiaRegla WHERE Codigo = 'CLASIFICACION_TICKET'), @Umbral);

    DECLARE @Total INT;
    SELECT @Total = COUNT(*)
    FROM AiaSugerencia s
    WHERE (@Estado IS NULL OR s.Estado = @Estado)
      AND (@Tipo IS NULL OR s.Tipo = @Tipo)
      AND (@Modulo IS NULL OR s.Modulo = @Modulo)
      AND (@Entidad IS NULL OR s.Entidad = @Entidad)
      AND (@IdEntidad IS NULL OR s.IdEntidad = @IdEntidad)
      AND (@IdUsuarioDestino IS NULL OR s.IdUsuarioDestino = @IdUsuarioDestino)
      AND (@RevisionEstado IS NULL OR s.RevisionEstado = @RevisionEstado)
      AND (@SoloParaRevisar = 0 OR (s.RevisionEstado = 'SinRevisar' AND (s.Estado = 'Rechazada' OR s.ValorFinalJson IS NOT NULL OR s.Confianza < CASE WHEN s.Tipo IN ('Clasificacion', 'Asignacion') THEN @UmbralClasificacion ELSE @Umbral END)));

    DECLARE @MaxPagina INT = CASE WHEN @Total = 0 THEN 1 ELSE (@Total + @TamanoPagina - 1) / @TamanoPagina END;
    SET @Pagina = CASE WHEN @Pagina IS NULL OR @Pagina < 1 THEN 1 WHEN @Pagina > @MaxPagina THEN @MaxPagina ELSE @Pagina END;

    SELECT s.IdSugerencia, s.Tipo, s.Modulo, s.Origen, s.Entidad, s.IdEntidad, s.Titulo, s.Entrada, s.Sugerencia, s.PayloadJson, s.Confianza,
           s.Estado, s.IdUsuarioDestino, ud.Nombre AS UsuarioDestino, s.FechaCreacion, s.FechaActualizacion,
           s.Decision, s.ValorFinalJson, s.MotivoDecision, s.IdUsuarioDecision, uc.Nombre AS UsuarioDecision, s.FechaDecision,
           s.RevisionEstado, s.RevisionCorreccion, s.RevisionObservacion, s.IdUsuarioRevision, s.FechaRevision,
           s.IdRegla, r.Codigo AS CodigoRegla, @Total AS Total, @Pagina AS Pagina
    FROM AiaSugerencia s
    LEFT JOIN AiaRegla r ON r.IdRegla = s.IdRegla
    LEFT JOIN Usuario ud ON ud.IdUsuario = s.IdUsuarioDestino
    LEFT JOIN Usuario uc ON uc.IdUsuario = s.IdUsuarioDecision
    WHERE (@Estado IS NULL OR s.Estado = @Estado)
      AND (@Tipo IS NULL OR s.Tipo = @Tipo)
      AND (@Modulo IS NULL OR s.Modulo = @Modulo)
      AND (@Entidad IS NULL OR s.Entidad = @Entidad)
      AND (@IdEntidad IS NULL OR s.IdEntidad = @IdEntidad)
      AND (@IdUsuarioDestino IS NULL OR s.IdUsuarioDestino = @IdUsuarioDestino)
      AND (@RevisionEstado IS NULL OR s.RevisionEstado = @RevisionEstado)
      AND (@SoloParaRevisar = 0 OR (s.RevisionEstado = 'SinRevisar' AND (s.Estado = 'Rechazada' OR s.ValorFinalJson IS NOT NULL OR s.Confianza < CASE WHEN s.Tipo IN ('Clasificacion', 'Asignacion') THEN @UmbralClasificacion ELSE @Umbral END)))
    ORDER BY s.FechaCreacion DESC, s.IdSugerencia DESC
    OFFSET (@Pagina - 1) * @TamanoPagina ROWS FETCH NEXT @TamanoPagina ROWS ONLY;
END;
