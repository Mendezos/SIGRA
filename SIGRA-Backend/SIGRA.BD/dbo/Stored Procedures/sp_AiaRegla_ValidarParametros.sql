-- AIA-008: validación de los parámetros de una regla, compartida por sp_AiaRegla_Guardar y sp_AiaRegla_Probar para que "Probar" rechace
-- exactamente lo mismo que rechazaría "Guardar". No devuelve filas: si algo no es válido lanza el error con el nombre del parámetro.
-- Reglas: JSON válido; parámetros que terminan en "Confianza" o "Porcentaje" entre 0 y 100; períodos, días, horas, minutos y umbrales
-- mayores a cero; y los umbrales de prioridad ordenados (crítica > alta > media).
CREATE PROCEDURE [dbo].[sp_AiaRegla_ValidarParametros]
    @ParametrosJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Mensaje NVARCHAR(400), @Critica DECIMAL(18, 4), @Alta DECIMAL(18, 4), @Media DECIMAL(18, 4);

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

    SET @Critica = TRY_CONVERT(DECIMAL(18, 4), JSON_VALUE(@ParametrosJson, '$.umbralCritica'));
    SET @Alta = TRY_CONVERT(DECIMAL(18, 4), JSON_VALUE(@ParametrosJson, '$.umbralAlta'));
    SET @Media = TRY_CONVERT(DECIMAL(18, 4), JSON_VALUE(@ParametrosJson, '$.umbralMedia'));
    IF @Critica IS NOT NULL AND @Alta IS NOT NULL AND @Critica <= @Alta THROW 50001, N'El umbral de prioridad crítica debe ser mayor al de prioridad alta.', 1;
    IF @Alta IS NOT NULL AND @Media IS NOT NULL AND @Alta <= @Media THROW 50001, N'El umbral de prioridad alta debe ser mayor al de prioridad media.', 1;
END;
