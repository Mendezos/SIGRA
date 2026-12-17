-- DAR-023 a 028: indicadores de giras. Fechas programadas en hora local; fechas reales (salida, regreso, llegada) en UTC.
-- Filtros: @IdTecnico, @Tipo (Programada|Express|Instalacion) y @Desde/@Hasta (historial, productividad y cumplimiento).
-- Sin fechas: desde el 1.º del mes de hace cinco meses hasta el fin del mes en curso.
CREATE PROCEDURE [dbo].[sp_Dashboard_Giras]
    @IdTecnico INT          = NULL,
    @Tipo      VARCHAR(20)  = NULL,
    @Desde     DATE         = NULL,
    @Hasta     DATE         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Hoy DATE = dbo.fn_HoyCR();
    IF @Desde IS NOT NULL AND @Hasta IS NOT NULL AND @Desde > @Hasta
        THROW 50001, 'El rango de fechas ingresado no es válido.', 1;
    DECLARE @H DATE = ISNULL(@Hasta, EOMONTH(@Hoy));
    DECLARE @D DATE = ISNULL(@Desde, DATEADD(MONTH, -5, DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1)));

    SELECT g.IdGira, g.Codigo, g.Nombre, g.Tipo, g.Estado, CAST(g.FechaInicioCR AS DATE) AS Dia, g.FechaInicioCR AS FechaInicio,
           g.MinutosEstimadosCierre,
           CASE WHEN g.FechaSalidaReal IS NOT NULL AND g.FechaRegresoReal IS NOT NULL THEN DATEDIFF(MINUTE, g.FechaSalidaReal, g.FechaRegresoReal) END AS MinutosReales,
           ISNULL((SELECT STRING_AGG(u.Nombre, ', ') FROM GiraTecnico gt INNER JOIN Usuario u ON u.IdUsuario = gt.IdUsuario WHERE gt.IdGira = g.IdGira), N'') AS Tecnicos,
           (SELECT COUNT(*) FROM GiraCliente gc WHERE gc.IdGira = g.IdGira) AS Clientes,
           (SELECT COUNT(*) FROM GiraClienteEquipo ge INNER JOIN GiraCliente gc ON gc.IdGiraCliente = ge.IdGiraCliente WHERE gc.IdGira = g.IdGira AND COALESCE(ge.IdTicket, ge.IdTicketExistente) IS NOT NULL) AS BoletasTotales,
           (SELECT COUNT(*) FROM GiraClienteEquipo ge INNER JOIN GiraCliente gc ON gc.IdGiraCliente = ge.IdGiraCliente
              INNER JOIN Ticket t ON t.IdTicket = COALESCE(ge.IdTicket, ge.IdTicketExistente) WHERE gc.IdGira = g.IdGira AND t.Estado = 'Cerrada') AS BoletasCerradas
    INTO #G
    FROM Gira g
    WHERE g.Estado <> 'Cancelada'
      AND (@IdTecnico IS NULL OR EXISTS (SELECT 1 FROM GiraTecnico gt WHERE gt.IdGira = g.IdGira AND gt.IdUsuario = @IdTecnico))
      AND (NULLIF(@Tipo, '') IS NULL OR g.Tipo = @Tipo);

    -- 1) Giras de hoy (DAR-023)
    SELECT IdGira, Nombre, Tipo, Estado, FechaInicio, Tecnicos, Clientes, BoletasTotales, BoletasCerradas
    FROM #G WHERE Dia = @Hoy
    ORDER BY CASE Estado WHEN 'En curso' THEN 0 WHEN 'Planificada' THEN 1 ELSE 2 END, FechaInicio;

    -- 2) Historial de giras realizadas (DAR-024)
    SELECT IdGira, Nombre, Tipo, Estado, FechaInicio, Tecnicos, Clientes, BoletasTotales, BoletasCerradas, MinutosEstimadosCierre, MinutosReales
    FROM #G WHERE Estado IN ('En curso', 'Cerrada') AND Dia BETWEEN @D AND @H
    ORDER BY FechaInicio DESC;

    -- 3) Productividad por técnico (DAR-025)
    SELECT u.IdUsuario AS IdTecnico, u.Nombre AS Tecnico,
           COUNT(DISTINCT g.IdGira) AS Giras,
           (SELECT COUNT(*) FROM GiraCliente gc INNER JOIN #G g2 ON g2.IdGira = gc.IdGira
              WHERE gc.IdTecnicoResponsable = u.IdUsuario AND gc.FechaLlegada IS NOT NULL AND g2.Dia BETWEEN @D AND @H) AS ClientesVisitados,
           (SELECT COUNT(*) FROM GiraClienteEquipo ge INNER JOIN GiraCliente gc ON gc.IdGiraCliente = ge.IdGiraCliente INNER JOIN #G g2 ON g2.IdGira = gc.IdGira
              INNER JOIN Ticket t ON t.IdTicket = COALESCE(ge.IdTicket, ge.IdTicketExistente) INNER JOIN TicketGestion tg ON tg.IdTicket = t.IdTicket
              WHERE tg.IdTecnicoAsignado = u.IdUsuario AND t.Estado = 'Cerrada' AND g2.Dia BETWEEN @D AND @H) AS BoletasCerradas,
           AVG(CASE WHEN g.MinutosReales IS NOT NULL THEN g.MinutosReales END) AS MinutosPromedio
    FROM Usuario u
    INNER JOIN Rol r ON r.IdRol = u.IdRol AND r.Nombre = N'Técnico'
    LEFT JOIN GiraTecnico gt ON gt.IdUsuario = u.IdUsuario
    LEFT JOIN #G g ON g.IdGira = gt.IdGira AND g.Estado IN ('En curso', 'Cerrada') AND g.Dia BETWEEN @D AND @H
    WHERE u.Activo = 1 AND (@IdTecnico IS NULL OR u.IdUsuario = @IdTecnico)
    GROUP BY u.IdUsuario, u.Nombre
    ORDER BY Giras DESC, u.Nombre;

    -- 4) Cobertura de visitas por cliente (DAR-026): última visita registrada, la que lleva más tiempo sin atenderse primero
    SELECT c.IdCliente, c.Empresa AS Cliente,
           MAX(CAST(gc.FechaLlegada AS DATE)) AS UltimaVisita,
           DATEDIFF(DAY, MAX(CAST(SWITCHOFFSET(TODATETIMEOFFSET(gc.FechaLlegada, '+00:00'), '-06:00') AS DATE)), @Hoy) AS DiasSinVisita,
           COUNT(CASE WHEN gc.FechaLlegada IS NOT NULL AND CAST(gc.FechaLlegada AS DATE) BETWEEN @D AND @H THEN 1 END) AS VisitasPeriodo
    FROM Cliente c
    LEFT JOIN GiraCliente gc ON gc.IdCliente = c.IdCliente AND gc.FechaLlegada IS NOT NULL
    WHERE c.Activo = 1
    GROUP BY c.IdCliente, c.Empresa
    ORDER BY CASE WHEN MAX(gc.FechaLlegada) IS NULL THEN 0 ELSE 1 END, MAX(gc.FechaLlegada), c.Empresa;

    -- 5) Planificado contra ejecutado, por mes (DAR-027)
    ;WITH Meses AS (
        SELECT DATEFROMPARTS(YEAR(@D), MONTH(@D), 1) AS Mes, 1 AS n
        UNION ALL
        SELECT DATEADD(MONTH, 1, Mes), n + 1 FROM Meses WHERE DATEADD(MONTH, 1, Mes) <= @H AND n < 36
    )
    SELECT m.Mes,
           (SELECT COUNT(*) FROM #G g WHERE g.Tipo <> 'Express' AND g.Dia >= m.Mes AND g.Dia < DATEADD(MONTH, 1, m.Mes)) AS Planificadas,
           (SELECT COUNT(*) FROM #G g WHERE g.Tipo <> 'Express' AND g.Estado = 'Cerrada' AND g.Dia >= m.Mes AND g.Dia < DATEADD(MONTH, 1, m.Mes)) AS Ejecutadas
    FROM Meses m
    ORDER BY m.Mes;
END
