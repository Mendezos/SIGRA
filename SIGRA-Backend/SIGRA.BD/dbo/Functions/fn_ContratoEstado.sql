-- Estado que se muestra de un contrato, calculado con la fecha de hoy en Costa Rica.
-- Es la ÚNICA regla del sistema: listados, detalle, inicio, clientes e informes la usan.
--   Programado: activado, pero su fecha de inicio todavía no llega.
--   Por vencer (30/90 días): vigente y vence dentro de ese plazo.
--   Vencido: pasó su fecha de vencimiento sin un contrato que lo renueve.
CREATE FUNCTION [dbo].[fn_ContratoEstado]
(
    @Estado VARCHAR(30),
    @FechaInicio DATE,
    @FechaVencimiento DATE,
    @TieneSucesor BIT
)
RETURNS NVARCHAR(30)
AS
BEGIN
    -- Hoy en Costa Rica (lo mismo que fn_HoyCR; se calcula aquí porque el sincronizador crea las funciones en orden alfabético).
    DECLARE @Hoy DATE = CONVERT(DATE, SYSDATETIMEOFFSET() AT TIME ZONE 'Central America Standard Time');
    RETURN CASE
        WHEN @Estado IN ('Activo', 'Renovado') AND @FechaVencimiento < @Hoy
             AND NOT (@Estado = 'Renovado' AND @TieneSucesor = 1) THEN N'Vencido'
        WHEN @Estado = 'Activo' AND @FechaInicio > @Hoy THEN N'Programado'
        WHEN @Estado = 'Activo' AND @FechaVencimiento <= DATEADD(DAY, 30, @Hoy) THEN N'Por vencer (30 días)'
        WHEN @Estado = 'Activo' AND @FechaVencimiento <= DATEADD(DAY, 90, @Hoy) THEN N'Por vencer (90 días)'
        ELSE @Estado
    END;
END
