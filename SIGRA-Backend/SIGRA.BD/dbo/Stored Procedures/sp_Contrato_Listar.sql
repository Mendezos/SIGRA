CREATE PROCEDURE sp_Contrato_Listar
    @Texto       VARCHAR(150) = NULL,
    @Estado      VARCHAR(30) = NULL,
    @Moneda      CHAR(3) = NULL,
    @IdCategoria INT = NULL,          -- tipo de equipo (categoría) que incluye el contrato
    @VenceDesde  DATE = NULL,
    @VenceHasta  DATE = NULL,
    @IdVendedor  INT = NULL,
    @IdTecnico   INT = NULL           -- técnico: solo contratos de clientes que atiende (boletas asignadas o paradas de sus giras)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT x.*
    FROM (
        SELECT c.IdContrato, c.Codigo, c.IdCliente, cl.Empresa, c.Estado AS EstadoRegistrado, dbo.fn_ContratoEstado(c.Estado, c.FechaInicio, c.FechaVencimiento,
               CASE WHEN EXISTS (SELECT 1 FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato) THEN 1 ELSE 0 END) AS Estado,
           dbo.fn_ContratoVigente(c.Estado, c.FechaInicio, c.FechaVencimiento) AS Vigente,
           c.FechaInicio, c.FechaVencimiento, c.MontoMensual, c.Moneda, c.Condiciones, c.CubreReparaciones, c.MontoCobertura, c.IdVendedor, v.Nombre AS Vendedor,
           c.MotivoCancelacion, c.FechaCancelacion, c.IdPlantilla, c.VersionPlantilla, p.Nombre AS PlantillaNombre, c.FechaFirma,
           c.ClausulasAdicionales, c.Responsabilidades, c.Penalizacion, c.IdContratoOrigen, dbo.fn_CodigoContrato(c.IdContratoOrigen) AS CodigoContratoOrigen,
           (SELECT TOP 1 s.IdContrato FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato ORDER BY s.IdContrato DESC) AS IdContratoSucesor,
           (SELECT TOP 1 s.Codigo FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato ORDER BY s.IdContrato DESC) AS CodigoContratoSucesor,
           c.PenalizacionMonto, c.PenalizacionJustificacion, c.ObservacionesCancelacion,
           cl.Contacto, cl.Telefono, cl.Correo, cl.Direccion,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM ContratoDocumento d WHERE d.IdContrato = c.IdContrato) THEN 1 ELSE 0 END AS BIT) AS TieneDocumento,
               (SELECT COUNT(*) FROM ContratoEquipo ce WHERE ce.IdContrato = c.IdContrato AND (ce.FechaDevolucion IS NULL OR (c.Estado = 'Vencido' AND ce.FechaDevolucion = CASE WHEN ce.FechaAsignacion > c.FechaVencimiento THEN ce.FechaAsignacion ELSE c.FechaVencimiento END)))
               + (SELECT COUNT(*) FROM ContratoEquipoBorrador b WHERE b.IdContrato = c.IdContrato) AS CantidadEquipos,
               ISNULL((SELECT STRING_AGG(q.NumeroSerie, ', ') FROM (
                           SELECT e.NumeroSerie FROM ContratoEquipo ce INNER JOIN Equipo e ON e.IdEquipo = ce.IdEquipo
                           WHERE ce.IdContrato = c.IdContrato AND (ce.FechaDevolucion IS NULL OR (c.Estado = 'Vencido' AND ce.FechaDevolucion = CASE WHEN ce.FechaAsignacion > c.FechaVencimiento THEN ce.FechaAsignacion ELSE c.FechaVencimiento END))
                           UNION ALL
                           SELECT e.NumeroSerie FROM ContratoEquipoBorrador b INNER JOIN Equipo e ON e.IdEquipo = b.IdEquipo
                           WHERE b.IdContrato = c.IdContrato) q), '') AS Series
        FROM Contrato c
        INNER JOIN Cliente cl ON cl.IdCliente = c.IdCliente
        LEFT JOIN Usuario v ON v.IdUsuario = c.IdVendedor
        LEFT JOIN PlantillaContrato p ON p.IdPlantilla = c.IdPlantilla
    ) x
    WHERE (@Estado IS NULL OR x.Estado = @Estado)
      AND (@Moneda IS NULL OR x.Moneda = @Moneda)
      AND (@IdVendedor IS NULL OR x.IdVendedor = @IdVendedor)
      AND (@IdTecnico IS NULL
           OR EXISTS (SELECT 1 FROM vw_TicketDetalle t WHERE t.IdCliente = x.IdCliente AND t.IdTecnicoAsignado = @IdTecnico AND t.Activo = 1)
           OR EXISTS (SELECT 1 FROM GiraCliente gc INNER JOIN GiraTecnico gt ON gt.IdGira = gc.IdGira
                      WHERE gc.IdCliente = x.IdCliente AND gt.IdUsuario = @IdTecnico))
      AND (@VenceDesde IS NULL OR x.FechaVencimiento >= @VenceDesde)
      AND (@VenceHasta IS NULL OR x.FechaVencimiento <= @VenceHasta)
      AND (@IdCategoria IS NULL OR EXISTS (
            SELECT 1 FROM (SELECT ce.IdEquipo FROM ContratoEquipo ce WHERE ce.IdContrato = x.IdContrato
                           UNION SELECT b.IdEquipo FROM ContratoEquipoBorrador b WHERE b.IdContrato = x.IdContrato) q
            INNER JOIN Equipo e ON e.IdEquipo = q.IdEquipo
            INNER JOIN ModeloEquipo m ON m.IdModelo = e.IdModelo
            WHERE m.IdCategoria = @IdCategoria))
      AND (@Texto IS NULL OR x.Empresa LIKE '%' + @Texto + '%'
           OR x.Codigo LIKE '%' + @Texto + '%'
           OR x.Series LIKE '%' + @Texto + '%')
    ORDER BY CASE WHEN @Estado LIKE 'Por vencer%' THEN x.FechaVencimiento END ASC, x.IdContrato DESC;
END
