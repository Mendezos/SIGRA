CREATE PROCEDURE [dbo].[sp_Gira_ActualizarEquipos]
    @IdGira INT, @IdGiraCliente INT, @IdUsuario INT, @IdTecnico INT, @IdEquipoManual INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Estado VARCHAR(30), @IdCliente INT, @Responsable INT;
        SELECT @Estado=Estado FROM Gira WITH (UPDLOCK,HOLDLOCK) WHERE IdGira=@IdGira;
        IF @Estado IS NULL THROW 50001, 'La gira no existe.', 1;
        IF @Estado<>'Planificada' THROW 50001, 'La planificación de esta gira no admite cambios.', 1;
        SELECT @IdCliente=IdCliente,@Responsable=IdTecnicoResponsable
        FROM GiraCliente WHERE IdGira=@IdGira AND IdGiraCliente=@IdGiraCliente;
        IF @IdCliente IS NULL THROW 50001, 'La parada no pertenece a esta gira.', 1;
        SET @IdTecnico=COALESCE(@Responsable,@IdTecnico);
        DECLARE @Antes NVARCHAR(MAX)=(SELECT IdEquipo,Origen,IdTicket,IdTicketExistente FROM GiraClienteEquipo
            WHERE IdGiraCliente=@IdGiraCliente ORDER BY IdEquipo FOR JSON PATH,INCLUDE_NULL_VALUES);
        IF NOT EXISTS(SELECT 1 FROM GiraTecnico WHERE IdGira=@IdGira AND IdUsuario=@IdTecnico)
            THROW 50001, 'Seleccione un técnico asignado a la gira.', 1;
        IF @Responsable IS NULL
            UPDATE GiraCliente SET IdTecnicoResponsable=@IdTecnico WHERE IdGiraCliente=@IdGiraCliente;
        IF @IdEquipoManual IS NOT NULL
        BEGIN
            IF NOT EXISTS(SELECT 1 FROM Equipo WHERE IdEquipo=@IdEquipoManual AND Estado<>'Dado de baja')
                THROW 50001, 'El equipo no existe o está dado de baja.', 1;
            IF EXISTS(SELECT 1 FROM GiraClienteEquipo WHERE IdGiraCliente=@IdGiraCliente AND IdEquipo=@IdEquipoManual)
                THROW 50001, 'El equipo ya está incluido en esta parada.', 1;
            INSERT GiraClienteEquipo(IdGiraCliente,IdEquipo,Origen) VALUES(@IdGiraCliente,@IdEquipoManual,'Manual');
        END
        ELSE
        BEGIN
            DECLARE @Vigentes TABLE(IdEquipo INT PRIMARY KEY);
            INSERT @Vigentes SELECT DISTINCT ce.IdEquipo FROM Contrato c JOIN ContratoEquipo ce ON ce.IdContrato=c.IdContrato
            JOIN Equipo e ON e.IdEquipo=ce.IdEquipo WHERE c.IdCliente=@IdCliente AND c.Estado IN ('Activo','Renovado')
                AND c.FechaInicio<=dbo.fn_HoyCR() AND c.FechaVencimiento>=dbo.fn_HoyCR()
                AND ce.FechaDevolucion IS NULL AND e.Estado<>'Dado de baja';
            DECLARE @Ticket INT,@Version VARBINARY(8),@Datos NVARCHAR(MAX)=N'{"motivo":"Equipo retirado del contrato de la gira"}';
            DECLARE retirados CURSOR LOCAL FAST_FORWARD FOR
                SELECT t.IdTicket,tg.Version FROM GiraClienteEquipo gce
                JOIN Ticket t ON t.IdTicket=gce.IdTicket JOIN TicketGestion tg ON tg.IdTicket=t.IdTicket
                WHERE gce.IdGiraCliente=@IdGiraCliente AND gce.Origen='Contrato'
                  AND NOT EXISTS(SELECT 1 FROM @Vigentes v WHERE v.IdEquipo=gce.IdEquipo)
                  AND t.Activo=1 AND t.Estado NOT IN ('Cerrada','Cancelada');
            OPEN retirados;
            FETCH NEXT FROM retirados INTO @Ticket,@Version;
            WHILE @@FETCH_STATUS=0
            BEGIN
                EXEC sp_Ticket_Cambiar @Ticket,@IdUsuario,'Cancelar',@Version,@Datos;
                FETCH NEXT FROM retirados INTO @Ticket,@Version;
            END;
            CLOSE retirados;
            DEALLOCATE retirados;
            DELETE gce FROM GiraClienteEquipo gce WHERE gce.IdGiraCliente=@IdGiraCliente AND gce.Origen='Contrato'
                AND NOT EXISTS(SELECT 1 FROM @Vigentes v WHERE v.IdEquipo=gce.IdEquipo);
            INSERT GiraClienteEquipo(IdGiraCliente,IdEquipo,Origen)
            SELECT @IdGiraCliente,v.IdEquipo,'Contrato' FROM @Vigentes v
            WHERE NOT EXISTS(SELECT 1 FROM GiraClienteEquipo gce WHERE gce.IdGiraCliente=@IdGiraCliente AND gce.IdEquipo=v.IdEquipo);
            UPDATE gce SET IdTicketExistente=NULL
            FROM GiraClienteEquipo gce JOIN Ticket t ON t.IdTicket=gce.IdTicketExistente
            WHERE gce.IdGiraCliente=@IdGiraCliente AND (t.Activo=0 OR t.Estado IN ('Cerrada','Cancelada'));
        END;
        EXEC dbo.sp_Gira_GenerarBoletas @IdGiraCliente,@IdTecnico,@IdUsuario;
        DECLARE @Despues NVARCHAR(MAX)=(SELECT IdEquipo,Origen,IdTicket,IdTicketExistente FROM GiraClienteEquipo
            WHERE IdGiraCliente=@IdGiraCliente ORDER BY IdEquipo FOR JSON PATH,INCLUDE_NULL_VALUES);
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT @IdCliente AS idCliente,@Responsable AS tecnicoAnterior,
            @IdTecnico AS tecnicoResponsable,JSON_QUERY(@Antes) AS antes,JSON_QUERY(@Despues) AS despues
            FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
        INSERT Auditoria(IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle)
        VALUES(@IdUsuario,'Giras','Gira',@IdGira,CASE WHEN @IdEquipoManual IS NULL THEN 'Actualizar equipos' ELSE 'Agregar equipo' END,@Detalle);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK;
        THROW;
    END CATCH
END;
