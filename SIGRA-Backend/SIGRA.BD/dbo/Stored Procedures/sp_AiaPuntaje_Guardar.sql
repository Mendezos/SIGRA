-- AIA-006: guarda (o recalcula) la prioridad de una alerta. Es un solo registro por alerta: al recalcular se actualiza el puntaje, el nivel
-- y el detalle (AIA-006 escenario 5), pero el ajuste manual vigente no se toca. El cálculo del puntaje lo hace el backend; aquí solo se guarda.
-- No devuelve filas y no escribe en la bitácora, porque se recalcula seguido. Niveles: Critica, Alta, Media, Baja.
CREATE PROCEDURE [dbo].[sp_AiaPuntaje_Guardar]
    @ClaveAlerta NVARCHAR(120), @Puntaje INT, @Nivel VARCHAR(10), @DetalleJson NVARCHAR(MAX) = NULL, @IdRegla INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NULLIF(LTRIM(RTRIM(@ClaveAlerta)), N'') IS NULL THROW 50001, N'Falta la clave de la alerta.', 1;
    IF @Puntaje IS NULL OR @Puntaje < 0 THROW 50001, N'El puntaje no puede ser negativo.', 1;
    IF @Nivel NOT IN ('Critica', 'Alta', 'Media', 'Baja') THROW 50001, N'El nivel de prioridad no es válido.', 1;
    IF @DetalleJson IS NOT NULL AND ISJSON(@DetalleJson) <> 1 THROW 50001, N'El detalle del puntaje no tiene un formato válido.', 1;

    UPDATE AiaPuntaje
    SET Puntaje = @Puntaje, Nivel = @Nivel, DetalleJson = @DetalleJson, IdRegla = @IdRegla, FechaCalculo = SYSUTCDATETIME()
    WHERE ClaveAlerta = @ClaveAlerta;
    IF @@ROWCOUNT > 0 RETURN;

    BEGIN TRY
        INSERT AiaPuntaje (ClaveAlerta, Puntaje, Nivel, DetalleJson, IdRegla) VALUES (@ClaveAlerta, @Puntaje, @Nivel, @DetalleJson, @IdRegla);
    END TRY
    BEGIN CATCH
        -- Otro proceso la creó en este instante (clave única): se actualiza esa, no es un error.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            UPDATE AiaPuntaje
            SET Puntaje = @Puntaje, Nivel = @Nivel, DetalleJson = @DetalleJson, IdRegla = @IdRegla, FechaCalculo = SYSUTCDATETIME()
            WHERE ClaveAlerta = @ClaveAlerta;
            RETURN;
        END;
        THROW;
    END CATCH;
END;
