-- Una sugerencia o aviso del agente por su id, con las mismas columnas que sp_AiaSugerencia_Listar. No devuelve filas si no existe.
-- Sirve para que el backend sepa de qué tipo y módulo es antes de decidir quién puede resolverla o revisarla.
CREATE PROCEDURE [dbo].[sp_AiaSugerencia_Obtener]
    @IdSugerencia BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.IdSugerencia, s.Tipo, s.Modulo, s.Origen, s.Entidad, s.IdEntidad, s.Titulo, s.Entrada, s.Sugerencia, s.PayloadJson, s.Confianza,
           s.Estado, s.IdUsuarioDestino, ud.Nombre AS UsuarioDestino, s.FechaCreacion, s.FechaActualizacion,
           s.Decision, s.ValorFinalJson, s.MotivoDecision, s.IdUsuarioDecision, uc.Nombre AS UsuarioDecision, s.FechaDecision,
           s.RevisionEstado, s.RevisionCorreccion, s.RevisionObservacion, s.IdUsuarioRevision, s.FechaRevision,
           s.IdRegla, r.Codigo AS CodigoRegla
    FROM AiaSugerencia s
    LEFT JOIN AiaRegla r ON r.IdRegla = s.IdRegla
    LEFT JOIN Usuario ud ON ud.IdUsuario = s.IdUsuarioDestino
    LEFT JOIN Usuario uc ON uc.IdUsuario = s.IdUsuarioDecision
    WHERE s.IdSugerencia = @IdSugerencia;
END;
