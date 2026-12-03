-- AIA-008 escenarios 1 a 3: guarda la configuración de una regla como una versión nueva. Si algo no es válido no cambia nada y la
-- versión anterior sigue vigente. Valida: condición, acción y responsable de escalamiento obligatorios; parámetros que terminan en
-- "Confianza" o "Porcentaje" entre 0 y 100; períodos, días, horas, minutos y umbrales mayores a cero. El mensaje nombra el parámetro.
-- Deja registro en la bitácora (AiaAccion) con el autor. Devuelve la regla ya guardada.
CREATE PROCEDURE [dbo].[sp_AiaRegla_Guardar]
    @Codigo VARCHAR(50), @Condicion NVARCHAR(500), @Accion NVARCHAR(200), @ResponsableEscalamiento NVARCHAR(100),
    @ParametrosJson NVARCHAR(MAX), @Activa BIT, @IdUsuario INT, @Observacion NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @IdRegla INT, @Version INT, @Mensaje NVARCHAR(400);

    SELECT @IdRegla = IdRegla FROM AiaRegla WHERE Codigo = @Codigo;
    IF @IdRegla IS NULL THROW 50001, N'La regla indicada no existe.', 1;
    IF NULLIF(LTRIM(RTRIM(@Condicion)), N'') IS NULL THROW 50001, N'La regla está incompleta: falta la condición.', 1;
    IF NULLIF(LTRIM(RTRIM(@Accion)), N'') IS NULL THROW 50001, N'La regla está incompleta: falta la acción.', 1;
    IF NULLIF(LTRIM(RTRIM(@ResponsableEscalamiento)), N'') IS NULL THROW 50001, N'La regla está incompleta: falta el responsable de escalamiento.', 1;
    IF @Activa IS NULL THROW 50001, N'Indique si la regla queda activa.', 1;
    IF @IdUsuario IS NULL THROW 50001, N'Falta el usuario que guarda el cambio.', 1;
    IF @ParametrosJson IS NULL OR ISJSON(@ParametrosJson) <> 1 THROW 50001, N'Los parámetros de la regla no tienen un formato válido.', 1;

    SELECT TOP 1 @Mensaje = CONCAT(N'El parámetro "', [key], N'" debe ser un número entre 0 y 100.')
    FROM OPENJSON(@ParametrosJson)
    WHERE ([key] LIKE N'%Confianza' OR [key] LIKE N'%Porcentaje')
      AND (TRY_CONVERT(DECIMAL(18, 4), [value]) IS NULL OR TRY_CONVERT(DECIMAL(18, 4), [value]) < 0 OR TRY_CONVERT(DECIMAL(18, 4), [value]) > 100)
    ORDER BY [key];
    IF @Mensaje IS NOT NULL THROW 50001, @Mensaje, 1;

    SELECT TOP 1 @Mensaje = CONCAT(N'El parámetro "', [key], N'" debe ser un número mayor a cero.')
    FROM OPENJSON(@ParametrosJson)
    WHERE ([key] LIKE N'%Dias' OR [key] LIKE N'%Horas' OR [key] LIKE N'%Minutos' OR [key] LIKE N'periodo%' OR [key] LIKE N'umbral%' OR [key] LIKE N'min%')
      AND [key] NOT LIKE N'%Confianza' AND [key] NOT LIKE N'%Porcentaje'
      AND (TRY_CONVERT(DECIMAL(18, 4), [value]) IS NULL OR TRY_CONVERT(DECIMAL(18, 4), [value]) <= 0)
    ORDER BY [key];
    IF @Mensaje IS NOT NULL THROW 50001, @Mensaje, 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE AiaRegla
        SET Condicion = LTRIM(RTRIM(@Condicion)), Accion = LTRIM(RTRIM(@Accion)),
            ResponsableEscalamiento = LTRIM(RTRIM(@ResponsableEscalamiento)), ParametrosJson = @ParametrosJson,
            Activa = @Activa, Version = Version + 1, FechaModificacion = SYSUTCDATETIME(), IdUsuarioModifico = @IdUsuario
        WHERE IdRegla = @IdRegla;

        SELECT @Version = Version FROM AiaRegla WHERE IdRegla = @IdRegla;

        INSERT AiaReglaVersion (IdRegla, Version, Condicion, Accion, ResponsableEscalamiento, ParametrosJson, Activa, Observacion, IdUsuario)
        VALUES (@IdRegla, @Version, LTRIM(RTRIM(@Condicion)), LTRIM(RTRIM(@Accion)), LTRIM(RTRIM(@ResponsableEscalamiento)),
                @ParametrosJson, @Activa, @Observacion, @IdUsuario);

        INSERT AiaAccion (IdUsuario, Modulo, Origen, TipoAccion, Entidad, IdEntidad, IdRegla, Resultado, Motivo, DatosJson)
        VALUES (@IdUsuario, 'IA', 'Usuario', 'Configuracion', 'regla', @IdRegla, @IdRegla, 'Exitoso',
                CONCAT(N'Se guardó la versión ', @Version, N' de la regla ', @Codigo, N'.'), @ParametrosJson);

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH;

    EXEC sp_AiaRegla_Listar @Codigo;
END;
