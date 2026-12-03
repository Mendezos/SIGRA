CREATE PROCEDURE sp_Contrato_MarcarVencidos
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Actualizados INT;
    DECLARE @Liberar TABLE (IdContrato INT, IdEquipo INT, PRIMARY KEY (IdContrato, IdEquipo));
    DECLARE @Disponibles TABLE (IdEquipo INT PRIMARY KEY);
    DECLARE @Sistema INT = (SELECT TOP 1 u.IdUsuario FROM Usuario u INNER JOIN Rol r ON r.IdRol = u.IdRol
                            WHERE u.Activo = 1 AND r.Nombre = N'Administrador del sistema' ORDER BY u.IdUsuario);

    BEGIN TRANSACTION;

    -- Un contrato renovado por otro (Renovado con sucesor) conserva su estado: ya fue sustituido, no "vence".
    UPDATE c SET Estado = 'Vencido'
    FROM Contrato c
    WHERE c.Estado IN ('Activo', 'Renovado') AND c.FechaVencimiento < dbo.fn_HoyCR()
      AND NOT (c.Estado = 'Renovado' AND EXISTS (SELECT 1 FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato));
    SET @Actualizados = @@ROWCOUNT;

    -- Los equipos de un contrato vencido vuelven a estar disponibles, salvo que ya haya una renovación en trámite.
    INSERT INTO @Liberar (IdContrato, IdEquipo)
    SELECT DISTINCT ce.IdContrato, ce.IdEquipo
    FROM ContratoEquipo ce INNER JOIN Contrato c ON c.IdContrato = ce.IdContrato
    INNER JOIN Equipo e ON e.IdEquipo = ce.IdEquipo
    WHERE c.Estado = 'Vencido' AND ce.FechaDevolucion IS NULL AND @Sistema IS NOT NULL
      -- Un equipo propiedad del cliente no se "devuelve": sigue siendo suyo y asociado a él.
      AND ISNULL(e.Propietario, '') <> 'Cliente'
      AND NOT EXISTS (SELECT 1 FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato AND s.Estado <> 'Cancelado');

    IF EXISTS (SELECT 1 FROM @Liberar)
    BEGIN
        UPDATE ce SET FechaDevolucion = CASE WHEN ce.FechaAsignacion > c.FechaVencimiento THEN ce.FechaAsignacion ELSE c.FechaVencimiento END
        FROM ContratoEquipo ce
        INNER JOIN Contrato c ON c.IdContrato = ce.IdContrato
        INNER JOIN @Liberar l ON l.IdContrato = ce.IdContrato AND l.IdEquipo = ce.IdEquipo
        WHERE ce.FechaDevolucion IS NULL;

        -- Los que están en el taller conservan su estado; al cerrar la boleta quedarán disponibles.
        UPDATE e SET Estado = 'Disponible'
        OUTPUT inserted.IdEquipo INTO @Disponibles (IdEquipo)
        FROM Equipo e
        WHERE e.Estado = 'Alquilado' AND e.IdEquipo IN (SELECT IdEquipo FROM @Liberar)
          AND NOT EXISTS (SELECT 1 FROM ContratoEquipo ce WHERE ce.IdEquipo = e.IdEquipo AND ce.FechaDevolucion IS NULL);

        -- Los accesorios descontados de bodega regresan al stock.
        UPDATE a SET a.Cantidad = a.Cantidad + x.Cantidad
        FROM AccesorioModelo a
        INNER JOIN (SELECT ca.IdAccesorioModelo, SUM(ca.Cantidad) AS Cantidad FROM ContratoAccesorio ca
                    WHERE ca.DescontadoDeStock = 1 AND ca.IdContrato IN (SELECT IdContrato FROM @Liberar)
                    GROUP BY ca.IdAccesorioModelo) x ON x.IdAccesorioModelo = a.IdAccesorioModelo;
        UPDATE ContratoAccesorio SET DescontadoDeStock = 0 WHERE IdContrato IN (SELECT IdContrato FROM @Liberar);

        INSERT INTO MovimientoInventario (IdEquipo, IdUsuario, TipoMovimiento, EstadoAnterior, EstadoNuevo, Observacion)
        SELECT IdEquipo, @Sistema, N'Devolución de cliente', 'Alquilado', 'Disponible',
               N'Vencimiento del contrato CT-' + RIGHT('0000' + CAST(IdContrato AS VARCHAR(10)), 4)
        FROM @Liberar WHERE IdEquipo IN (SELECT IdEquipo FROM @Disponibles);

        INSERT INTO BitacoraEquipo (IdEquipo, Descripcion)
        SELECT IdEquipo, N'Liberado por el vencimiento del contrato CT-' + RIGHT('0000' + CAST(IdContrato AS VARCHAR(10)), 4) + N'.'
        FROM @Liberar;

        INSERT INTO Notificacion (IdUsuario, IdModulo, Titulo, Mensaje, Entidad, IdEntidad)
        SELECT u.IdUsuario, 3, N'Verificar devolución de equipos',
               N'El contrato CT-' + RIGHT('0000' + CAST(g.IdContrato AS VARCHAR(10)), 4) + N' venció. Verifique que los '
               + CAST(g.Equipos AS NVARCHAR(10)) + N' equipo(s) fueron devueltos.', N'Contrato', g.IdContrato
        FROM (SELECT IdContrato, COUNT(*) AS Equipos FROM @Liberar GROUP BY IdContrato) g
        CROSS JOIN Usuario u
        INNER JOIN Rol r ON r.IdRol = u.IdRol
        WHERE u.Activo = 1 AND r.Nombre IN (N'Coordinador técnico', N'Administrador del sistema');
    END

    COMMIT TRANSACTION;
    SELECT @Actualizados AS Actualizados;
END
