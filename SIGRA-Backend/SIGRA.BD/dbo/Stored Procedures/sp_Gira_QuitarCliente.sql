CREATE PROCEDURE [dbo].[sp_Gira_QuitarCliente]
    @IdGira INT, @IdGiraCliente INT, @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Estado VARCHAR(30), @IdCliente INT;
        SELECT @Estado=Estado FROM Gira WITH (UPDLOCK,HOLDLOCK) WHERE IdGira=@IdGira;
        IF @Estado IS NULL THROW 50001, 'La gira no existe.', 1;
        IF @Estado <> 'Planificada' THROW 50001, 'La planificación de esta gira no admite cambios.', 1;
        SELECT @IdCliente=IdCliente FROM GiraCliente WHERE IdGiraCliente=@IdGiraCliente AND IdGira=@IdGira;
        IF @IdCliente IS NULL THROW 50001, 'La parada no existe en esta gira.', 1;
        DECLARE @Antes NVARCHAR(MAX)=(SELECT IdCliente AS idCliente,OrdenVisita AS ordenVisita,
            MinutosEstimados AS minutosEstimados,IdTecnicoResponsable AS idTecnicoResponsable,IdTicketExpress AS idTicketExpress,
            JSON_QUERY((SELECT IdEquipo,Origen,IdTicket,IdTicketExistente FROM GiraClienteEquipo WHERE IdGiraCliente=@IdGiraCliente FOR JSON PATH,INCLUDE_NULL_VALUES)) AS equipos
            FROM GiraCliente WHERE IdGiraCliente=@IdGiraCliente FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
        DECLARE @IdTicket INT, @Version VARBINARY(8), @Datos NVARCHAR(MAX)=N'{"motivo":"Cliente retirado de la gira"}';
        DECLARE tickets CURSOR LOCAL FAST_FORWARD FOR
            SELECT t.IdTicket, tg.Version FROM GiraClienteEquipo gce
            JOIN Ticket t ON t.IdTicket=gce.IdTicket JOIN TicketGestion tg ON tg.IdTicket=t.IdTicket
            WHERE gce.IdGiraCliente=@IdGiraCliente AND t.Activo=1 AND t.Estado NOT IN ('Cerrada','Cancelada')
            UNION
            SELECT t.IdTicket,tg.Version FROM GiraCliente gc
            JOIN Ticket t ON t.IdTicket=gc.IdTicketExpress JOIN TicketGestion tg ON tg.IdTicket=t.IdTicket
            WHERE gc.IdGiraCliente=@IdGiraCliente AND t.Activo=1 AND t.Estado NOT IN ('Cerrada','Cancelada');
        OPEN tickets;
        FETCH NEXT FROM tickets INTO @IdTicket,@Version;
        WHILE @@FETCH_STATUS=0
        BEGIN
            EXEC sp_Ticket_Cambiar @IdTicket,@IdUsuario,'Cancelar',@Version,@Datos;
            FETCH NEXT FROM tickets INTO @IdTicket,@Version;
        END;
        CLOSE tickets;
        DEALLOCATE tickets;
        DELETE FROM GiraClienteEquipo WHERE IdGiraCliente=@IdGiraCliente;
        DELETE FROM GiraCliente WHERE IdGiraCliente=@IdGiraCliente;
        ;WITH orden AS (
            SELECT IdGiraCliente, ROW_NUMBER() OVER(ORDER BY OrdenVisita,IdGiraCliente) AS Nuevo
            FROM GiraCliente WHERE IdGira=@IdGira
        )
        UPDATE gc SET OrdenVisita=o.Nuevo FROM GiraCliente gc JOIN orden o ON o.IdGiraCliente=gc.IdGiraCliente;
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Antes) AS antes FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT Auditoria (IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle)
        VALUES (@IdUsuario,'Giras','Gira',@IdGira,'Quitar cliente',@Detalle);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH
END;
