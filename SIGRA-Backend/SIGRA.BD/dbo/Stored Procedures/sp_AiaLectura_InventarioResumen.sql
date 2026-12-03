-- AIA-001: cuántos equipos y unidades hay por estado en el inventario (solo lectura).
CREATE PROCEDURE [dbo].[sp_AiaLectura_InventarioResumen]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.Estado, COUNT(*) AS Equipos, SUM(e.Cantidad) AS Unidades
    FROM Equipo e
    GROUP BY e.Estado
    ORDER BY e.Estado;
END;
