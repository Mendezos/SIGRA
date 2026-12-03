-- Deja una fila en el historial del agente (AiaAccion). La llaman otros procedimientos y el backend; no devuelve filas, solo @IdAccion.
-- Origen: Regla, Modelo o Usuario. Resultado: Exitoso, Denegado, SinDatos, Ambiguo, Pendiente o Error. @IdUsuario NULL = proceso automático.
CREATE PROCEDURE [dbo].[sp_AiaAccion_Registrar]
    @Origen VARCHAR(10), @TipoAccion VARCHAR(30), @IdUsuario INT = NULL, @Modulo VARCHAR(30) = NULL,
    @Entidad VARCHAR(30) = NULL, @IdEntidad INT = NULL, @IdRegla INT = NULL, @IdSugerencia BIGINT = NULL,
    @Pregunta NVARCHAR(1000) = NULL, @Respuesta NVARCHAR(MAX) = NULL, @Confianza DECIMAL(5, 2) = NULL,
    @Resultado VARCHAR(20) = 'Exitoso', @Motivo NVARCHAR(500) = NULL, @RequiereAprobacion BIT = 0,
    @IdUsuarioEscalamiento INT = NULL, @DatosJson NVARCHAR(MAX) = NULL, @IdAccion BIGINT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @IdAccion = NULL;
    IF @Origen NOT IN ('Regla', 'Modelo', 'Usuario') THROW 50001, N'El origen de la acción no es válido.', 1;
    IF NULLIF(LTRIM(RTRIM(@TipoAccion)), '') IS NULL THROW 50001, N'Falta el tipo de acción.', 1;
    IF @Resultado NOT IN ('Exitoso', 'Denegado', 'SinDatos', 'Ambiguo', 'Pendiente', 'Error') THROW 50001, N'El resultado de la acción no es válido.', 1;
    IF @Confianza IS NOT NULL AND (@Confianza < 0 OR @Confianza > 100) THROW 50001, N'La confianza debe estar entre 0 y 100.', 1;
    IF @DatosJson IS NOT NULL AND ISJSON(@DatosJson) <> 1 THROW 50001, N'Los datos de la acción no tienen un formato válido.', 1;

    INSERT AiaAccion (IdUsuario, Modulo, Origen, TipoAccion, Entidad, IdEntidad, IdRegla, IdSugerencia, Pregunta, Respuesta, Confianza,
                      Resultado, Motivo, RequiereAprobacion, IdUsuarioEscalamiento, DatosJson)
    VALUES (@IdUsuario, @Modulo, @Origen, @TipoAccion, @Entidad, @IdEntidad, @IdRegla, @IdSugerencia, @Pregunta, @Respuesta, @Confianza,
            @Resultado, @Motivo, ISNULL(@RequiereAprobacion, 0), @IdUsuarioEscalamiento, @DatosJson);
    SET @IdAccion = SCOPE_IDENTITY();
END;
