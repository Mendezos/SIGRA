CREATE PROCEDURE sp_Contrato_Obtener
    @IdContrato INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.IdContrato, c.Codigo, cl.Empresa, c.Estado AS EstadoRegistrado, dbo.fn_ContratoEstado(c.Estado, c.FechaInicio, c.FechaVencimiento,
               CASE WHEN EXISTS (SELECT 1 FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato) THEN 1 ELSE 0 END) AS Estado,
           dbo.fn_ContratoVigente(c.Estado, c.FechaInicio, c.FechaVencimiento) AS Vigente,
           c.FechaInicio, c.FechaVencimiento, c.MontoMensual, c.Moneda, c.Condiciones, c.CubreReparaciones, c.MontoCobertura, c.IdVendedor, v.Nombre AS Vendedor,
           c.MotivoCancelacion, c.FechaCancelacion, c.IdPlantilla, c.VersionPlantilla, p.Nombre AS PlantillaNombre, c.FechaFirma,
           c.ClausulasAdicionales, c.Responsabilidades, c.Penalizacion, c.IdContratoOrigen, dbo.fn_CodigoContrato(c.IdContratoOrigen) AS CodigoContratoOrigen,
           (SELECT TOP 1 s.IdContrato FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato ORDER BY s.IdContrato DESC) AS IdContratoSucesor,
           (SELECT TOP 1 s.Codigo FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato ORDER BY s.IdContrato DESC) AS CodigoContratoSucesor,
           c.PenalizacionMonto, c.PenalizacionJustificacion, c.ObservacionesCancelacion,
           cl.Contacto, cl.Telefono, cl.Correo, cl.Direccion,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM ContratoDocumento d WHERE d.IdContrato = c.IdContrato) THEN 1 ELSE 0 END AS BIT) AS TieneDocumento, 0 AS CantidadEquipos, '' AS Series
    FROM Contrato c
        INNER JOIN Cliente cl ON cl.IdCliente = c.IdCliente
        LEFT JOIN Usuario v ON v.IdUsuario = c.IdVendedor
        LEFT JOIN PlantillaContrato p ON p.IdPlantilla = c.IdPlantilla
    WHERE c.IdContrato = @IdContrato;
END
