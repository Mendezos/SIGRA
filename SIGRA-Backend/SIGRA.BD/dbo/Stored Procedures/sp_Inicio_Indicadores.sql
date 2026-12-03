-- Indicadores de la pantalla de inicio y de los encabezados de módulo. Todo sale de los registros actuales.
CREATE PROCEDURE [dbo].[sp_Inicio_Indicadores]
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Hoy DATE = dbo.fn_HoyCR();
    DECLARE @Mes DATE = DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1);
    DECLARE @Trimestre DATE = DATEFROMPARTS(YEAR(@Hoy), ((MONTH(@Hoy) - 1) / 3) * 3 + 1, 1);

    DECLARE @Abiertas TABLE (NumeroBoleta BIGINT, Tecnico NVARCHAR(150));
    INSERT @Abiertas SELECT NumeroBoleta, Tecnico FROM vw_TicketDetalle WHERE Activo = 1 AND Estado IN ('Creada', 'Asignada', 'En proceso');

    DECLARE @Vigentes TABLE (IdContrato INT, IdCliente INT, FechaVencimiento DATE);
    INSERT @Vigentes SELECT IdContrato, IdCliente, FechaVencimiento FROM Contrato
    WHERE Estado = 'Activo' AND FechaVencimiento >= @Hoy; -- igual que el listado de contratos

    SELECT
        (SELECT COUNT(*) FROM @Abiertas) AS BoletasAbiertas,
        (SELECT COUNT(*) FROM @Abiertas WHERE Tecnico IS NULL) AS BoletasSinTecnico,
        (SELECT TOP 1 NumeroBoleta FROM @Abiertas ORDER BY NumeroBoleta) AS PrimeraBoleta,
        (SELECT TOP 1 Tecnico FROM @Abiertas ORDER BY NumeroBoleta) AS PrimerTecnico,
        (SELECT COUNT(*) FROM @Vigentes) AS ContratosVigentes,
        (SELECT COUNT(*) FROM @Vigentes WHERE FechaVencimiento <= DATEADD(DAY, 90, @Hoy)) AS ContratosPorVencer,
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
