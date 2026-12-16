-- Regla única de "contrato vigente": activado (o renovado, mientras corre su plazo) y con hoy dentro de sus fechas.
-- Un contrato Programado (todavía no inicia) o Vencido no cuenta como vigente.
CREATE FUNCTION [dbo].[fn_ContratoVigente]
(
    @Estado VARCHAR(30),
    @FechaInicio DATE,
    @FechaVencimiento DATE
)
RETURNS BIT
AS
BEGIN
    -- Hoy en Costa Rica (lo mismo que fn_HoyCR; se calcula aquí porque el sincronizador crea las funciones en orden alfabético).
    DECLARE @Hoy DATE = CONVERT(DATE, SYSDATETIMEOFFSET() AT TIME ZONE 'Central America Standard Time');
    RETURN CASE WHEN @Estado IN ('Activo', 'Renovado') AND @FechaInicio <= @Hoy AND @FechaVencimiento >= @Hoy THEN 1 ELSE 0 END;
END
