-- AIA-006: puntaje y nivel de prioridad de una alerta. Puntaje = peso por urgencia (1 a 3) + peso por cada día de atraso, con tope de días.
-- Nivel: Critica, Alta, Media o Baja según los umbrales. Los pesos y umbrales son parámetros de la regla PRIORIDAD_ALERTAS (provisionales).
-- Es una función en línea para que el mismo cálculo lo usen la lista de alertas y la simulación de la regla sin repetir la fórmula.
CREATE FUNCTION [dbo].[fn_AiaPrioridad] (
    @Urgencia INT, @DiasAtraso INT, @PesoUrgencia INT, @PesoDia INT, @TopeDias INT,
    @UmbralCritica INT, @UmbralAlta INT, @UmbralMedia INT)
RETURNS TABLE
AS
RETURN
(
    SELECT x.Puntaje,
           CASE WHEN x.Puntaje >= @UmbralCritica THEN 'Critica'
                WHEN x.Puntaje >= @UmbralAlta THEN 'Alta'
                WHEN x.Puntaje >= @UmbralMedia THEN 'Media'
                ELSE 'Baja' END AS Nivel
    FROM (SELECT @PesoUrgencia * @Urgencia
                 + @PesoDia * (CASE WHEN @DiasAtraso < 0 THEN 0 WHEN @DiasAtraso > @TopeDias THEN @TopeDias ELSE @DiasAtraso END) AS Puntaje) x
);
