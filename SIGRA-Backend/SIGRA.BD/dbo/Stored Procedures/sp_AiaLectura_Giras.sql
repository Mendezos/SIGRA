-- AIA-001: giras que cubren una fecha (no canceladas), con coordinador, técnicos y cantidad de clientes (solo lectura).
CREATE PROCEDURE [dbo].[sp_AiaLectura_Giras]
    @Fecha DATE
AS
BEGIN
    SET NOCOUNT ON;
    IF @Fecha IS NULL THROW 50001, N'Falta la fecha de las giras.', 1;

    SELECT g.Nombre, g.Tipo, g.Estado,
           CONVERT(VARCHAR(16), g.FechaInicioCR, 120) AS Inicio, CONVERT(VARCHAR(16), g.FechaFin, 120) AS Fin,
           co.Nombre AS Coordinador,
           (SELECT STRING_AGG(CONVERT(NVARCHAR(150), u.Nombre), N', ') FROM GiraTecnico gt INNER JOIN Usuario u ON u.IdUsuario = gt.IdUsuario WHERE gt.IdGira = g.IdGira) AS Tecnicos,
           (SELECT COUNT(*) FROM GiraCliente gc WHERE gc.IdGira = g.IdGira) AS Clientes,
           COUNT(*) OVER () AS TotalCoincidencias
    FROM Gira g
    LEFT JOIN Usuario co ON co.IdUsuario = g.IdCoordinador
    WHERE g.Estado <> N'Cancelada'
      AND @Fecha BETWEEN CONVERT(DATE, g.FechaInicioCR) AND CONVERT(DATE, ISNULL(g.FechaFin, g.FechaInicioCR))
    ORDER BY g.FechaInicioCR;
END;
