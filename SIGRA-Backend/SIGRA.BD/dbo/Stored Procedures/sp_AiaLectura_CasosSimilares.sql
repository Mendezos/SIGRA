-- AIA-002: boletas ya cerradas de equipos parecidos a los de una boleta (misma serie, o misma marca y modelo), con lo que se encontró y se hizo.
-- Solo lectura. No devuelve contacto ni costos. La usa el backend al armar las ayudas de una boleta; no forma parte del catálogo del chatbot.
-- Orden: primero los de la misma serie, luego los cerrados más recientemente.
CREATE PROCEDURE [dbo].[sp_AiaLectura_CasosSimilares]
    @IdTicket INT, @Maximo INT = 5
AS
BEGIN
    SET NOCOUNT ON;
    IF @IdTicket IS NULL OR @IdTicket < 1 THROW 50001, N'La boleta indicada no es válida.', 1;
    SET @Maximo = CASE WHEN @Maximo IS NULL OR @Maximo < 1 THEN 5 WHEN @Maximo > 10 THEN 10 ELSE @Maximo END;

    SELECT TOP (@Maximo) x.NumeroBoleta, x.Empresa, x.Coincidencia, x.NumeroSerie, x.Marca, x.Modelo, x.Problema,
           x.Hallazgos, x.Acciones, x.Resolucion, x.FechaCierre
    FROM (
        SELECT g.NumeroBoleta, g.Empresa, te.NumeroSerie, te.Marca, te.Modelo,
               CASE WHEN te.NumeroSerie IS NOT NULL AND te.NumeroSerie = base.NumeroSerie THEN N'Misma serie' ELSE N'Mismo modelo' END AS Coincidencia,
               LEFT(te.Problema, 250) AS Problema,
               LEFT(JSON_VALUE(g.TrabajoJson, '$.hallazgos'), 250) AS Hallazgos,
               LEFT(JSON_VALUE(g.TrabajoJson, '$.acciones'), 250) AS Acciones,
               LEFT(JSON_VALUE(g.TrabajoJson, '$.resolucion'), 120) AS Resolucion,
               CONVERT(VARCHAR(10), g.FechaCierre, 120) AS FechaCierre, g.FechaCierre AS CierreOrden,
               ROW_NUMBER() OVER (PARTITION BY g.IdTicket ORDER BY CASE WHEN te.NumeroSerie = base.NumeroSerie THEN 0 ELSE 1 END) AS Orden
        FROM TicketEquipo base
        INNER JOIN TicketEquipo te ON te.IdTicket <> base.IdTicket
                                  AND ((base.NumeroSerie IS NOT NULL AND te.NumeroSerie = base.NumeroSerie)
                                       OR (base.Marca IS NOT NULL AND base.Modelo IS NOT NULL AND te.Marca = base.Marca AND te.Modelo = base.Modelo))
        INNER JOIN Ticket t ON t.IdTicket = te.IdTicket AND t.Activo = 1 AND t.Estado = N'Cerrada'
        INNER JOIN TicketGestion g ON g.IdTicket = t.IdTicket
        WHERE base.IdTicket = @IdTicket
    ) x
    WHERE x.Orden = 1
    ORDER BY CASE WHEN x.Coincidencia = N'Misma serie' THEN 0 ELSE 1 END, x.CierreOrden DESC;
END;
