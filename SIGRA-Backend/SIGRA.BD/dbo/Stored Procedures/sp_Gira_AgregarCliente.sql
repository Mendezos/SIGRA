CREATE PROCEDURE [dbo].[sp_Gira_AgregarCliente]
    @IdGira INT, @IdCliente INT, @IdTecnico INT, @IdUsuario INT, @MinutosEstimados INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Estado VARCHAR(30), @IdGiraCliente INT, @Orden INT;
        SELECT @Estado = Estado FROM Gira WITH (UPDLOCK, HOLDLOCK) WHERE IdGira = @IdGira;
        IF @Estado IS NULL THROW 50001, 'La gira no existe.', 1;
        IF @Estado <> 'Planificada' THROW 50001, 'La planificación de esta gira no admite cambios.', 1;
        IF NOT EXISTS (SELECT 1 FROM Cliente WHERE IdCliente = @IdCliente AND Activo = 1)
            THROW 50001, 'El cliente seleccionado está inactivo o no existe.', 1;
        IF NOT EXISTS (SELECT 1 FROM GiraTecnico WHERE IdGira = @IdGira AND IdUsuario = @IdTecnico)
            THROW 50001, 'Seleccione un técnico asignado a la gira.', 1;
        IF @MinutosEstimados < 0 THROW 50001, 'La duración estimada no puede ser negativa.', 1;
        IF EXISTS (SELECT 1 FROM GiraCliente WHERE IdGira = @IdGira AND IdCliente = @IdCliente)
            THROW 50001, 'Este cliente ya fue agregado a la gira', 1;

        SELECT @Orden = COALESCE(MAX(OrdenVisita), 0) + 1 FROM GiraCliente WHERE IdGira = @IdGira;
        INSERT INTO GiraCliente (IdGira, IdCliente, OrdenVisita, MinutosEstimados, IdTecnicoResponsable)
        VALUES (@IdGira, @IdCliente, @Orden, @MinutosEstimados, @IdTecnico);
        SET @IdGiraCliente = SCOPE_IDENTITY();
        INSERT INTO GiraClienteEquipo (IdGiraCliente, IdEquipo, Origen)
        SELECT DISTINCT @IdGiraCliente, ce.IdEquipo, 'Contrato'
        FROM Contrato c JOIN ContratoEquipo ce ON ce.IdContrato = c.IdContrato
        JOIN Equipo e ON e.IdEquipo = ce.IdEquipo
        WHERE c.IdCliente = @IdCliente AND c.Estado IN ('Activo', 'Renovado')
          AND c.FechaInicio <= dbo.fn_HoyCR() AND c.FechaVencimiento >= dbo.fn_HoyCR()
          AND ce.FechaDevolucion IS NULL AND e.Estado <> 'Dado de baja';

        EXEC dbo.sp_Gira_GenerarBoletas @IdGiraCliente, @IdTecnico, @IdUsuario;
        DECLARE @Despues NVARCHAR(MAX)=(SELECT @IdCliente AS idCliente, @Orden AS ordenVisita,
            @MinutosEstimados AS minutosEstimados, @IdTecnico AS idTecnicoResponsable,
            JSON_QUERY((SELECT IdEquipo,Origen,IdTicket,IdTicketExistente FROM GiraClienteEquipo WHERE IdGiraCliente=@IdGiraCliente FOR JSON PATH,INCLUDE_NULL_VALUES)) AS equipos
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Despues) AS despues FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT INTO Auditoria (IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle)
        VALUES (@IdUsuario,'Giras','Gira',@IdGira,'Agregar cliente',@Detalle);
        COMMIT;
        SELECT @IdGiraCliente;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH
END;
