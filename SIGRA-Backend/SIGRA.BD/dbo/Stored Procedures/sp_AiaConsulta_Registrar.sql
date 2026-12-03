-- AIA-001: guarda el detalle técnico de una pregunta al asistente (consulta predefinida elegida, modelo, tokens, tiempo, error).
-- No devuelve filas, solo @IdConsulta. Estado: Ok, Denegada, Ambigua, SinDatos o Error.
CREATE PROCEDURE [dbo].[sp_AiaConsulta_Registrar]
    @IdConversacion UNIQUEIDENTIFIER, @IdUsuario INT, @Estado VARCHAR(15) = 'Ok', @IdAccion BIGINT = NULL,
    @CodigoConsulta VARCHAR(60) = NULL, @ParametrosJson NVARCHAR(MAX) = NULL, @Proveedor VARCHAR(40) = NULL, @Modelo VARCHAR(80) = NULL,
    @TokensEntrada INT = NULL, @TokensSalida INT = NULL, @DuracionMs INT = NULL, @Error NVARCHAR(500) = NULL,
    @IdConsulta BIGINT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @IdConsulta = NULL;
    IF @IdConversacion IS NULL OR @IdUsuario IS NULL THROW 50001, N'Faltan la conversación o el usuario de la consulta.', 1;
    IF @Estado NOT IN ('Ok', 'Denegada', 'Ambigua', 'SinDatos', 'Error') THROW 50001, N'El estado de la consulta no es válido.', 1;
    IF @ParametrosJson IS NOT NULL AND ISJSON(@ParametrosJson) <> 1 THROW 50001, N'Los parámetros de la consulta no tienen un formato válido.', 1;

    INSERT AiaConsulta (IdAccion, IdConversacion, IdUsuario, CodigoConsulta, ParametrosJson, Proveedor, Modelo, TokensEntrada, TokensSalida,
                        DuracionMs, Estado, Error)
    VALUES (@IdAccion, @IdConversacion, @IdUsuario, @CodigoConsulta, @ParametrosJson, @Proveedor, @Modelo, @TokensEntrada, @TokensSalida,
            @DuracionMs, @Estado, LEFT(@Error, 500));
    SET @IdConsulta = SCOPE_IDENTITY();
END;
