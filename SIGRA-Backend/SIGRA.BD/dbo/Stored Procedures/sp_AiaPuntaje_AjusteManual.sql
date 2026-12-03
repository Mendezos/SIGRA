-- AIA-006 escenario 4: una persona autorizada cambia la prioridad de una alerta. Se conserva la calculada (Nivel) y el cambio queda aparte
-- con el motivo, el autor y la fecha, y también en la bitácora. Quién puede hacerlo lo valida el backend.
CREATE PROCEDURE [dbo].[sp_AiaPuntaje_AjusteManual]
    @ClaveAlerta NVARCHAR(120), @NivelManual VARCHAR(10), @Motivo NVARCHAR(300), @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @NivelCalculado VARCHAR(10), @DatosJson NVARCHAR(MAX);

    IF @NivelManual NOT IN ('Critica', 'Alta', 'Media', 'Baja') THROW 50001, N'El nivel de prioridad no es válido.', 1;
    IF NULLIF(LTRIM(RTRIM(@Motivo)), N'') IS NULL THROW 50001, N'Escriba el motivo del cambio de prioridad.', 1;
    IF @IdUsuario IS NULL THROW 50001, N'Falta el usuario que cambia la prioridad.', 1;

    SELECT @NivelCalculado = Nivel FROM AiaPuntaje WHERE ClaveAlerta = @ClaveAlerta;
    IF @NivelCalculado IS NULL THROW 50001, N'La alerta todavía no tiene una prioridad calculada.', 1;

    SET @DatosJson = (SELECT @ClaveAlerta AS claveAlerta, @NivelCalculado AS nivelCalculado, @NivelManual AS nivelManual FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE AiaPuntaje
        SET NivelManual = @NivelManual, MotivoManual = LTRIM(RTRIM(@Motivo)), IdUsuarioManual = @IdUsuario, FechaManual = SYSUTCDATETIME()
        WHERE ClaveAlerta = @ClaveAlerta;

        INSERT AiaAccion (IdUsuario, Modulo, Origen, TipoAccion, Resultado, Motivo, DatosJson)
        VALUES (@IdUsuario, 'IA', 'Usuario', 'Prioridad', 'Exitoso', LTRIM(RTRIM(@Motivo)), @DatosJson);

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH;
END;
