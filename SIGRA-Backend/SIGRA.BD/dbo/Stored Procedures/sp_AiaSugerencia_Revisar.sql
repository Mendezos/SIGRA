-- AIA-009 escenarios 2 y 3: revisión del administrador sobre una sugerencia. Aprobar (observación opcional) la suma al conjunto de ejemplos
-- aprobados. Rechazar exige la corrección y el motivo, y conserva la corrección para revisiones futuras. Cada sugerencia se revisa una vez.
-- El acceso (solo administrador) y el registro del intento no autorizado (escenario 4) los resuelve el backend con la bitácora.
CREATE PROCEDURE [dbo].[sp_AiaSugerencia_Revisar]
    @IdSugerencia BIGINT, @Aprobar BIT, @IdUsuario INT, @Correccion NVARCHAR(MAX) = NULL, @Observacion NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @Revision VARCHAR(12), @Modulo VARCHAR(30), @Entidad VARCHAR(30), @IdEntidad INT, @IdRegla INT, @Confianza DECIMAL(5, 2);

    IF @Aprobar IS NULL THROW 50001, N'Indique si aprueba o rechaza la sugerencia.', 1;
    IF @IdUsuario IS NULL THROW 50001, N'Falta el usuario que revisa.', 1;
    IF @Aprobar = 0 AND (NULLIF(LTRIM(RTRIM(@Correccion)), N'') IS NULL OR NULLIF(LTRIM(RTRIM(@Observacion)), N'') IS NULL)
        THROW 50001, N'Para rechazar escriba la corrección y el motivo.', 1;

    SELECT @Revision = RevisionEstado, @Modulo = Modulo, @Entidad = Entidad, @IdEntidad = IdEntidad, @IdRegla = IdRegla, @Confianza = Confianza
    FROM AiaSugerencia WHERE IdSugerencia = @IdSugerencia;
    IF @Revision IS NULL THROW 50001, N'La sugerencia no existe.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE AiaSugerencia
        SET RevisionEstado = CASE WHEN @Aprobar = 1 THEN 'Aprobada' ELSE 'Rechazada' END,
            RevisionCorreccion = CASE WHEN @Aprobar = 1 THEN NULL ELSE LTRIM(RTRIM(@Correccion)) END,
            RevisionObservacion = NULLIF(LTRIM(RTRIM(@Observacion)), N''),
            IdUsuarioRevision = @IdUsuario, FechaRevision = SYSUTCDATETIME()
        WHERE IdSugerencia = @IdSugerencia AND RevisionEstado = 'SinRevisar';
        IF @@ROWCOUNT = 0 THROW 50001, N'Esta sugerencia ya fue revisada.', 1;

        INSERT AiaAccion (IdUsuario, Modulo, Origen, TipoAccion, Entidad, IdEntidad, IdRegla, IdSugerencia, Confianza, Resultado, Motivo)
        VALUES (@IdUsuario, @Modulo, 'Usuario', 'Revision', @Entidad, @IdEntidad, @IdRegla, @IdSugerencia, @Confianza, 'Exitoso',
                CASE WHEN @Aprobar = 1 THEN N'El administrador aprobó la sugerencia.' ELSE N'El administrador rechazó la sugerencia y dejó una corrección.' END);

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH;
END;
