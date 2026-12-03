-- Crea una sugerencia o aviso del agente (AIA-002 a 005 y 007). Si trae @ClaveUnica y ya hay una pendiente con esa clave, no crea otra:
-- actualiza la existente con los datos nuevos (AIA-005 escenario 3 y AIA-007 escenario 3) y @Creada queda en 0.
-- Solo se registra en la bitácora cuando se crea una nueva, para que los procesos periódicos no llenen el historial con cada revisión.
-- Los avisos (FallaRepetida, ClienteAnomalias) no requieren aprobación; lo demás sí, porque el agente solo propone.
-- No devuelve filas: la llaman otros procedimientos y el backend. Devuelve @IdSugerencia y @Creada.
CREATE PROCEDURE [dbo].[sp_AiaSugerencia_Crear]
    @Tipo VARCHAR(30), @Modulo VARCHAR(30), @Entidad VARCHAR(30), @IdEntidad INT, @Titulo NVARCHAR(200),
    @Origen VARCHAR(10) = 'Regla', @IdRegla INT = NULL, @Entrada NVARCHAR(MAX) = NULL, @Sugerencia NVARCHAR(MAX) = NULL,
    @PayloadJson NVARCHAR(MAX) = NULL, @Confianza DECIMAL(5, 2) = NULL, @IdUsuarioDestino INT = NULL, @ClaveUnica NVARCHAR(150) = NULL,
    @CodigoRegla VARCHAR(40) = NULL, @IdSugerencia BIGINT = NULL OUTPUT, @Creada BIT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @IdSugerencia = NULL;
    SET @Creada = 0;

    -- El backend puede indicar la regla por su código en vez de su identificador.
    IF @IdRegla IS NULL AND @CodigoRegla IS NOT NULL SELECT @IdRegla = IdRegla FROM AiaRegla WHERE Codigo = @CodigoRegla;

    IF @Tipo NOT IN ('CasoSimilar', 'Clasificacion', 'Asignacion', 'BorradorReporte', 'FallaRepetida', 'ClienteAnomalias') THROW 50001, N'El tipo de sugerencia no es válido.', 1;
    IF @Origen NOT IN ('Regla', 'Modelo') THROW 50001, N'El origen de la sugerencia no es válido.', 1;
    IF NULLIF(LTRIM(RTRIM(@Titulo)), N'') IS NULL THROW 50001, N'Falta el título de la sugerencia.', 1;
    IF NULLIF(LTRIM(RTRIM(@Modulo)), '') IS NULL OR NULLIF(LTRIM(RTRIM(@Entidad)), '') IS NULL OR @IdEntidad IS NULL THROW 50001, N'Falta el módulo o el registro al que se refiere la sugerencia.', 1;
    IF @Confianza IS NOT NULL AND (@Confianza < 0 OR @Confianza > 100) THROW 50001, N'La confianza debe estar entre 0 y 100.', 1;
    IF @PayloadJson IS NOT NULL AND ISJSON(@PayloadJson) <> 1 THROW 50001, N'Los datos de la sugerencia no tienen un formato válido.', 1;

    IF @ClaveUnica IS NOT NULL
    BEGIN
        UPDATE AiaSugerencia
        SET Titulo = @Titulo, Entrada = @Entrada, Sugerencia = @Sugerencia, PayloadJson = @PayloadJson, Confianza = @Confianza,
            FechaActualizacion = SYSUTCDATETIME()
        WHERE ClaveUnica = @ClaveUnica AND Estado = 'Pendiente';
        IF @@ROWCOUNT > 0
        BEGIN
            SELECT @IdSugerencia = IdSugerencia FROM AiaSugerencia WHERE ClaveUnica = @ClaveUnica AND Estado = 'Pendiente';
            RETURN;
        END;
    END;

    BEGIN TRY
        INSERT AiaSugerencia (Tipo, Modulo, IdRegla, Origen, Entidad, IdEntidad, Titulo, Entrada, Sugerencia, PayloadJson, Confianza,
                              IdUsuarioDestino, ClaveUnica)
        VALUES (@Tipo, @Modulo, @IdRegla, @Origen, @Entidad, @IdEntidad, @Titulo, @Entrada, @Sugerencia, @PayloadJson, @Confianza,
                @IdUsuarioDestino, @ClaveUnica);
        SET @IdSugerencia = SCOPE_IDENTITY();
        SET @Creada = 1;
    END TRY
    BEGIN CATCH
        -- Otro proceso creó la misma sugerencia en este instante (índice único de ClaveUnica): se actualiza esa, no es un error.
        IF @ClaveUnica IS NOT NULL AND ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            UPDATE AiaSugerencia
            SET Titulo = @Titulo, Entrada = @Entrada, Sugerencia = @Sugerencia, PayloadJson = @PayloadJson, Confianza = @Confianza,
                FechaActualizacion = SYSUTCDATETIME()
            WHERE ClaveUnica = @ClaveUnica AND Estado = 'Pendiente';
            SELECT @IdSugerencia = IdSugerencia FROM AiaSugerencia WHERE ClaveUnica = @ClaveUnica AND Estado = 'Pendiente';
            RETURN;
        END;
        THROW;
    END CATCH;

    INSERT AiaAccion (IdUsuario, Modulo, Origen, TipoAccion, Entidad, IdEntidad, IdRegla, IdSugerencia, Confianza, Resultado, Motivo,
                      RequiereAprobacion, IdUsuarioEscalamiento, DatosJson)
    VALUES (NULL, @Modulo, @Origen, CASE WHEN @Tipo IN ('FallaRepetida', 'ClienteAnomalias') THEN 'Alerta' ELSE 'Sugerencia' END,
            @Entidad, @IdEntidad, @IdRegla, @IdSugerencia, @Confianza, 'Pendiente', @Titulo,
            CASE WHEN @Tipo IN ('FallaRepetida', 'ClienteAnomalias') THEN 0 ELSE 1 END, @IdUsuarioDestino, @PayloadJson);
END;
