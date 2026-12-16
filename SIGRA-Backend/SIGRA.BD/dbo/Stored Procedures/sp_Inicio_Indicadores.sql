-- Indicadores de la pantalla de inicio y de los encabezados de módulo. Todo sale de los registros actuales.
-- @IdTecnico: si viene, las boletas y giras se limitan a las de ese técnico (el técnico solo ve su trabajo).
CREATE PROCEDURE [dbo].[sp_Inicio_Indicadores]
    @IdTecnico INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Hoy DATE = dbo.fn_HoyCR();
    DECLARE @Mes DATE = DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1);
    DECLARE @Trimestre DATE = DATEFROMPARTS(YEAR(@Hoy), ((MONTH(@Hoy) - 1) / 3) * 3 + 1, 1);

    DECLARE @Abiertas TABLE (NumeroBoleta BIGINT, Tecnico NVARCHAR(150));
    INSERT @Abiertas SELECT NumeroBoleta, Tecnico FROM vw_TicketDetalle WHERE Activo = 1 AND Estado IN ('Creada', 'Asignada', 'En proceso')
      AND (@IdTecnico IS NULL OR IdTecnicoAsignado = @IdTecnico);

    DECLARE @Vigentes TABLE (IdContrato INT, IdCliente INT, FechaVencimiento DATE);
    INSERT @Vigentes SELECT IdContrato, IdCliente, FechaVencimiento FROM Contrato
    WHERE dbo.fn_ContratoVigente(Estado, FechaInicio, FechaVencimiento) = 1; -- la misma regla que contratos y clientes

    SELECT
        (SELECT COUNT(*) FROM @Abiertas) AS BoletasAbiertas,
        (SELECT COUNT(*) FROM @Abiertas WHERE Tecnico IS NULL) AS BoletasSinTecnico,
        (SELECT TOP 1 NumeroBoleta FROM @Abiertas ORDER BY NumeroBoleta) AS PrimeraBoleta,
        (SELECT TOP 1 Tecnico FROM @Abiertas ORDER BY NumeroBoleta) AS PrimerTecnico,
        (SELECT COUNT(*) FROM @Vigentes) AS ContratosVigentes,
        (SELECT COUNT(*) FROM @Vigentes v WHERE v.FechaVencimiento <= DATEADD(DAY, 90, @Hoy)
            AND NOT EXISTS (SELECT 1 FROM Contrato s WHERE s.IdContratoOrigen = v.IdContrato)) AS ContratosPorVencer,
        (SELECT COUNT(*) FROM Contrato WHERE dbo.fn_ContratoEstado(Estado, FechaInicio, FechaVencimiento, 0) = N'Programado') AS ContratosProgramados,
        (SELECT COUNT(*) FROM Gira g WHERE g.Estado IN ('Planificada', 'En curso')
            AND (@IdTecnico IS NULL OR EXISTS (SELECT 1 FROM GiraTecnico gt WHERE gt.IdGira = g.IdGira AND gt.IdUsuario = @IdTecnico))) AS GirasPendientes,
        (SELECT COUNT(*) FROM Gira g WHERE g.Estado = 'En curso'
            AND (@IdTecnico IS NULL OR EXISTS (SELECT 1 FROM GiraTecnico gt WHERE gt.IdGira = g.IdGira AND gt.IdUsuario = @IdTecnico))) AS GirasEnCurso,
        (SELECT ISNULL(SUM(Total), 0) FROM Factura WHERE Estado = 'Emitida' AND Moneda = 'CRC' AND Fecha >= @Mes AND Fecha < DATEADD(MONTH, 1, @Mes)) AS FacturadoMes,
        (SELECT ISNULL(SUM(Total), 0) FROM Factura WHERE Estado = 'Emitida' AND Moneda = 'USD' AND Fecha >= @Mes AND Fecha < DATEADD(MONTH, 1, @Mes)) AS FacturadoMesUsd,
        (SELECT COUNT(*) FROM Factura WHERE Estado = 'Emitida' AND Fecha >= @Mes AND Fecha < DATEADD(MONTH, 1, @Mes)) AS FacturasMes,
        (SELECT COUNT(*) FROM Factura WHERE Estado = 'Emitida' AND EstadoCobro <> 'Pagada') AS PagosPendientes,
        (SELECT COUNT(*) FROM Equipo WHERE Estado = 'En garantía') AS EquiposEnGarantia,
        (SELECT COUNT(*) FROM SolicitudFrecuencia WHERE Estado = 'Vigente') AS FrecuenciasVigentes,
        (SELECT COUNT(*) FROM SolicitudFrecuencia WHERE Estado = 'Por renovar') AS FrecuenciasPorRenovar,
        (SELECT COUNT(*) FROM SolicitudFrecuencia WHERE Estado = 'Vencida') AS FrecuenciasVencidas,
        (SELECT COUNT(*) FROM Cliente WHERE Activo = 1) AS ClientesActivos,
        (SELECT COUNT(DISTINCT v.IdCliente) FROM @Vigentes v INNER JOIN Cliente c ON c.IdCliente = v.IdCliente WHERE c.Activo = 1) AS ClientesConContrato,
        (SELECT COUNT(*) FROM Cliente WHERE CONVERT(DATE, DATEADD(HOUR, -6, FechaRegistro)) >= @Trimestre) AS ClientesNuevosTrimestre;
END
