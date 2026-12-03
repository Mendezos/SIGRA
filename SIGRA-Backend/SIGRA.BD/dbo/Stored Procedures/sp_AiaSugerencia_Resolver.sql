-- Decisión de una persona sobre una sugerencia o aviso (AIA-003 escenarios 4 y 5, AIA-005 escenario 4, AIA-007 escenario 4).
-- @NuevoEstado: Aceptada o Rechazada para sugerencias; Atendida (o Rechazada) para avisos. Rechazar exige el motivo.
-- @Decision es una etiqueta opcional; en una falla repetida es obligatoria y debe ser ContinuarServicio, SolicitarBaja o RevisionEspecial (AIA-005). @ValorFinalJson guarda lo que la
-- persona aplicó de verdad cuando eligió otra cosa, y la propuesta original no se toca (queda en PayloadJson).
-- Este procedimiento solo registra la decisión: aplicar el cambio (asignar, clasificar, cerrar) lo hace el flujo del módulo correspondiente.
-- Quién puede decidir lo valida el backend con los permisos del módulo del registro, no esta base de datos.
CREATE PROCEDURE [dbo].[sp_AiaSugerencia_Resolver]
    @IdSugerencia BIGINT, @NuevoEstado VARCHAR(12), @IdUsuario INT, @Decision VARCHAR(30) = NULL,
    @MotivoDecision NVARCHAR(500) = NULL, @ValorFinalJson NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @Tipo VARCHAR(30), @Modulo VARCHAR(30), @Entidad VARCHAR(30), @IdEntidad INT, @IdRegla INT, @Confianza DECIMAL(5, 2);

    IF @NuevoEstado NOT IN ('Aceptada', 'Rechazada', 'Atendida') THROW 50001, N'La decisión no es válida.', 1;
    IF @IdUsuario IS NULL THROW 50001, N'Falta el usuario que decide.', 1;
    IF @NuevoEstado = 'Rechazada' AND NULLIF(LTRIM(RTRIM(@MotivoDecision)), N'') IS NULL THROW 50001, N'Escriba el motivo del rechazo.', 1;
    IF @ValorFinalJson IS NOT NULL AND ISJSON(@ValorFinalJson) <> 1 THROW 50001, N'El valor elegido no tiene un formato válido.', 1;

    SELECT @Tipo = Tipo, @Modulo = Modulo, @Entidad = Entidad, @IdEntidad = IdEntidad, @IdRegla = IdRegla, @Confianza = Confianza
    FROM AiaSugerencia WHERE IdSugerencia = @IdSugerencia;
    IF @Tipo IS NULL THROW 50001, N'La sugerencia no existe.', 1;
    IF @NuevoEstado = 'Atendida' AND @Tipo NOT IN ('FallaRepetida', 'ClienteAnomalias') THROW 50001, N'Solo los avisos se marcan como atendidos.', 1;
    IF @NuevoEstado = 'Aceptada' AND @Tipo IN ('FallaRepetida', 'ClienteAnomalias') THROW 50001, N'Los avisos se marcan como atendidos, no como aceptados.', 1;
    IF @Tipo = 'FallaRepetida' AND @NuevoEstado = 'Atendida' AND ISNULL(@Decision, '') NOT IN ('ContinuarServicio', 'SolicitarBaja', 'RevisionEspecial')
        THROW 50001, N'Elija una decisión: continuar el servicio, solicitar la baja o pedir una revisión especial.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE AiaSugerencia
        SET Estado = @NuevoEstado, Decision = @Decision, MotivoDecision = NULLIF(LTRIM(RTRIM(@MotivoDecision)), N''),
            ValorFinalJson = @ValorFinalJson, IdUsuarioDecision = @IdUsuario, FechaDecision = SYSUTCDATETIME(),
            FechaActualizacion = SYSUTCDATETIME()
        WHERE IdSugerencia = @IdSugerencia AND Estado = 'Pendiente';
        IF @@ROWCOUNT = 0 THROW 50001, N'La sugerencia ya fue resuelta.', 1;

        INSERT AiaAccion (IdUsuario, Modulo, Origen, TipoAccion, Entidad, IdEntidad, IdRegla, IdSugerencia, Confianza, Resultado, Motivo, DatosJson)
        VALUES (@IdUsuario, @Modulo, 'Usuario', 'Decision', @Entidad, @IdEntidad, @IdRegla, @IdSugerencia, @Confianza, 'Exitoso',
                CONCAT(N'La sugerencia quedó como ', @NuevoEstado, ISNULL(CONCAT(N' (', @Decision, N')'), N''), N'.'), @ValorFinalJson);

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH;
END;
