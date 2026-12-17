CREATE PROCEDURE [dbo].[sp_Gira_CrearExpress]
    @IdCliente INT, @IdTecnico INT, @Motivo NVARCHAR(500), @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Bloqueo INT, @IdGira INT, @IdTicket INT, @Datos NVARCHAR(MAX), @Solicitud UNIQUEIDENTIFIER=NEWID(),
                @Empresa NVARCHAR(150), @Contacto NVARCHAR(150), @Telefono NVARCHAR(20), @Correo NVARCHAR(150);
        EXEC @Bloqueo=sp_getapplock @Resource='SIGRA_Gira_Crear',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
        IF @Bloqueo<0 THROW 50002, 'No se pudo reservar la planificación. Intente nuevamente.', 1;
        SELECT @Empresa=Empresa,@Contacto=COALESCE(NULLIF(Contacto,''),Empresa),
            @Telefono=COALESCE(NULLIF(Telefono,''),'Sin teléfono'),@Correo=Correo
        FROM Cliente WHERE IdCliente=@IdCliente AND Activo=1;
        IF @Empresa IS NULL THROW 50001, 'El cliente seleccionado está inactivo o no existe.', 1;
        IF NOT EXISTS (SELECT 1 FROM Usuario u JOIN Rol r ON r.IdRol=u.IdRol
                       WHERE u.IdUsuario=@IdTecnico AND u.Activo=1 AND r.Activo=1 AND r.Nombre COLLATE Latin1_General_100_CI_AI='Tecnico')
            THROW 50001, 'Seleccione un técnico activo válido.', 1;
        IF NULLIF(LTRIM(RTRIM(@Motivo)),'') IS NULL THROW 50001, 'Ingrese el motivo de la emergencia.', 1;
        INSERT Gira (Nombre,FechaInicio,Estado,Tipo,Objetivo,MotivoExpress,IdCoordinador)
        VALUES ('Gira express',DATEADD(HOUR,-6,SYSUTCDATETIME()),'Planificada','Express',@Motivo,@Motivo,@IdUsuario);
        VALUES ('Gira express',SYSUTCDATETIME(),'Planificada','Express',@Motivo,@Motivo,@IdUsuario);
        SET @IdGira=SCOPE_IDENTITY();
        INSERT GiraTecnico (IdGira,IdUsuario) VALUES (@IdGira,@IdTecnico);
        SET @Datos=(SELECT @Solicitud AS solicitud,@IdCliente AS idCliente,@Empresa AS empresa,@Contacto AS contacto,
            @Telefono AS telefono,@Correo AS correo,N'Mantenimiento correctivo' AS tipoServicio,@Motivo AS motivoGira,
            JSON_QUERY('[]') AS equipos FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        DECLARE @Resultado TABLE(IdTicket INT);
        INSERT INTO @Resultado EXEC sp_Ticket_Registrar @Datos,@IdUsuario;
        SELECT @IdTicket=IdTicket FROM @Resultado;
        EXEC sp_Ticket_AsignarInterno @IdTicket,@IdUsuario,@IdTecnico,0,1;
        INSERT GiraCliente(IdGira,IdCliente,OrdenVisita,IdTicketExpress,IdTecnicoResponsable)
        VALUES(@IdGira,@IdCliente,1,@IdTicket,@IdTecnico);
        INSERT GiraTicket(IdGira,IdTicket) VALUES(@IdGira,@IdTicket);
        DECLARE @Despues NVARCHAR(MAX)=(SELECT @IdCliente AS idCliente,@IdTecnico AS idTecnico,@Motivo AS motivo,@IdTicket AS idTicket FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Despues) AS despues FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT Auditoria(IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle) VALUES(@IdUsuario,'Giras','Gira',@IdGira,'Crear express',@Detalle);
        COMMIT;
        SELECT @IdGira;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK;
        THROW;
    END CATCH
END;
