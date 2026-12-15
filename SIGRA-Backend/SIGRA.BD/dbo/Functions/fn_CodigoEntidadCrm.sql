-- Código propio del registro afectado por un evento de auditoría CRM (no se muestra el identificador interno).
CREATE FUNCTION dbo.fn_CodigoEntidadCrm (@Entidad VARCHAR(50), @Id INT)
RETURNS VARCHAR(20)
AS
BEGIN
    RETURN CASE @Entidad
        WHEN 'Prospecto'           THEN (SELECT Codigo FROM dbo.Prospecto WHERE IdProspecto = @Id)
        WHEN 'Cliente'             THEN (SELECT Codigo FROM dbo.Cliente WHERE IdCliente = @Id)
        WHEN 'ContactoEmpresa'     THEN (SELECT Codigo FROM dbo.ContactoEmpresa WHERE IdContactoEmpresa = @Id)
        WHEN 'InteraccionCRM'      THEN (SELECT Codigo FROM dbo.InteraccionCRM WHERE IdInteraccion = @Id)
        WHEN 'NotaCRM'             THEN (SELECT Codigo FROM dbo.NotaCRM WHERE IdNota = @Id)
        WHEN 'Seguimiento'         THEN (SELECT Codigo FROM dbo.SeguimientoCRM WHERE IdSeguimiento = @Id)
        WHEN 'SeguimientoCRM'      THEN (SELECT Codigo FROM dbo.SeguimientoCRM WHERE IdSeguimiento = @Id)
        WHEN 'SerieContacto'       THEN (SELECT Codigo FROM dbo.SerieContactoCRM WHERE IdSerie = @Id)
        WHEN 'RecordatorioBateria' THEN (SELECT Codigo FROM dbo.RecordatorioBateria WHERE IdRecordatorio = @Id)
        WHEN 'Cotizacion'          THEN (SELECT Codigo FROM dbo.Cotizacion WHERE IdCotizacion = @Id)
    END;
END
