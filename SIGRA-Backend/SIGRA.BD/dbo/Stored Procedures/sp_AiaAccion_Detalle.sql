-- AIA-010 escenario 2: detalle completo de un evento: regla aplicada (con su versión actual), si requería aprobación, los datos usados
-- y el resultado final (incluido el estado de la sugerencia, si la hubo).
CREATE PROCEDURE [dbo].[sp_AiaAccion_Detalle]
    @IdAccion BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM AiaAccion WHERE IdAccion = @IdAccion) THROW 50001, N'El evento solicitado no existe.', 1;

    SELECT a.IdAccion, a.Fecha, a.IdUsuario, u.Nombre AS Usuario, a.Modulo, a.Origen, a.TipoAccion, a.Entidad, a.IdEntidad,
           a.IdRegla, r.Codigo AS CodigoRegla, r.Nombre AS NombreRegla, r.Condicion AS CondicionRegla, r.Accion AS AccionRegla, r.Version AS VersionRegla,
           a.IdSugerencia, s.Tipo AS TipoSugerencia, s.Estado AS EstadoSugerencia, s.RevisionEstado,
           a.Pregunta, a.Respuesta, a.Confianza, a.Resultado, a.Motivo, a.RequiereAprobacion,
           a.IdUsuarioEscalamiento, e.Nombre AS ResponsableEscalamiento, a.DatosJson
    FROM AiaAccion a
    LEFT JOIN Usuario u ON u.IdUsuario = a.IdUsuario
    LEFT JOIN Usuario e ON e.IdUsuario = a.IdUsuarioEscalamiento
    LEFT JOIN AiaRegla r ON r.IdRegla = a.IdRegla
    LEFT JOIN AiaSugerencia s ON s.IdSugerencia = a.IdSugerencia
    WHERE a.IdAccion = @IdAccion;
END;
