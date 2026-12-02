CREATE PROCEDURE [dbo].[sp_Gira_Cancelar]
    @IdGira INT, @IdUsuario INT, @Motivo NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Estado VARCHAR(30);
        SELECT @Estado = Estado FROM Gira WITH (UPDLOCK, HOLDLOCK) WHERE IdGira = @IdGira;
        IF @Estado IS NULL THROW 50001, 'La gira no existe.', 1;
        IF @Estado <> 'Planificada' THROW 50001, 'La gira ya no puede cancelarse por su estado actual', 1;
        IF NULLIF(LTRIM(RTRIM(@Motivo)), '') IS NULL THROW 50001, 'Ingresá el motivo de cancelación.', 1;

        DECLARE @IdTicket INT, @Version VARBINARY(8), @Datos NVARCHAR(MAX);
        SET @Datos = (SELECT @Motivo AS motivo FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        DECLARE tickets CURSOR LOCAL FAST_FORWARD FOR
            SELECT t.IdTicket, g.Version
            FROM GiraTicket gt JOIN Ticket t ON t.IdTicket = gt.IdTicket
            JOIN TicketGestion g ON g.IdTicket = t.IdTicket
            WHERE gt.IdGira = @IdGira AND t.Activo = 1 AND t.Estado NOT IN ('Cerrada', 'Cancelada');
        OPEN tickets;
        FETCH NEXT FROM tickets INTO @IdTicket, @Version;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            EXEC sp_Ticket_Cambiar @IdTicket, @IdUsuario, 'Cancelar', @Version, @Datos;
            FETCH NEXT FROM tickets INTO @IdTicket, @Version;
        END;
        CLOSE tickets;
        DEALLOCATE tickets;

        UPDATE Gira SET Estado = 'Cancelada', MotivoCancelacion = @Motivo,
            FechaCancelacion = SYSUTCDATETIME(), IdUsuarioCancela = @IdUsuario
        WHERE IdGira = @IdGira;
        DECLARE @Antes NVARCHAR(MAX)=N'{"estado":"Planificada"}';
        DECLARE @Despues NVARCHAR(MAX)=(SELECT 'Cancelada' AS estado,@Motivo AS motivo,@IdUsuario AS usuario,
            (SELECT FechaCancelacion FROM Gira WHERE IdGira=@IdGira) AS fecha FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Antes) AS antes,JSON_QUERY(@Despues) AS despues FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT INTO Auditoria (IdUsuario, Modulo, Entidad, IdEntidad, Accion, Detalle)
        VALUES (@IdUsuario, 'Giras', 'Gira', @IdGira, 'Cancelar', @Detalle);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH
END;
