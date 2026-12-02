CREATE PROCEDURE [dbo].[sp_Gira_OperacionTecnico]
    @IdGira INT, @IdUsuario INT, @Operacion VARCHAR(20),
    @Item NVARCHAR(100) = NULL, @IdGiraCliente INT = NULL,
    @IdEquipo INT = NULL, @ConfirmarConflicto BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Estado VARCHAR(30), @Tipo VARCHAR(20), @Antes NVARCHAR(MAX), @Despues NVARCHAR(MAX);
        SELECT @Estado=Estado, @Tipo=Tipo FROM Gira WITH (UPDLOCK,HOLDLOCK) WHERE IdGira=@IdGira;
        IF @Estado IS NULL THROW 50001, 'La gira no existe.', 1;
        IF NOT EXISTS (SELECT 1 FROM GiraTecnico WHERE IdGira=@IdGira AND IdUsuario=@IdUsuario)
            THROW 50001, 'La gira no está asignada a tu usuario.', 1;
        IF @Operacion='Checklist'
        BEGIN
            IF @Estado<>'Planificada' OR @Tipo<>'Instalacion'
                THROW 50001, 'El checklist solo puede completarse antes de iniciar una gira de instalación.', 1;
            IF NOT EXISTS (SELECT 1 FROM GiraChecklist WHERE IdGira=@IdGira AND Item=@Item)
                THROW 50001, 'El elemento del checklist no existe.', 1;
            IF @IdEquipo IS NOT NULL AND NOT EXISTS(SELECT 1 FROM Equipo WITH (UPDLOCK,HOLDLOCK) WHERE IdEquipo=@IdEquipo)
                THROW 50001, 'El equipo seleccionado no existe.', 1;
            IF @IdEquipo IS NOT NULL AND @ConfirmarConflicto=0 AND (
                EXISTS(SELECT 1 FROM Equipo WHERE IdEquipo=@IdEquipo AND (Estado<>'Disponible' OR Cantidad<1))
                OR EXISTS(SELECT 1 FROM ContratoEquipo ce JOIN Contrato c ON c.IdContrato=ce.IdContrato
                          WHERE ce.IdEquipo=@IdEquipo AND ce.FechaDevolucion IS NULL AND c.Estado IN ('Activo','Renovado','Vencido'))
                OR EXISTS(SELECT 1 FROM GiraChecklist gc JOIN Gira g ON g.IdGira=gc.IdGira
                          WHERE gc.IdEquipo=@IdEquipo AND gc.Confirmado=1 AND gc.IdGira<>@IdGira AND g.Estado NOT IN ('Cancelada','Cerrada')))
                THROW 50003, 'El equipo no está disponible o ya está asignado a otra gira o contrato. ¿Deseás continuar?', 1;
            SELECT @Antes=(SELECT Item AS item, Confirmado AS confirmado FROM GiraChecklist WHERE IdGira=@IdGira AND Item=@Item FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            UPDATE GiraChecklist SET Confirmado=1, IdEquipo=@IdEquipo, IdUsuarioConfirma=@IdUsuario, FechaConfirmacion=SYSUTCDATETIME()
            WHERE IdGira=@IdGira AND Item=@Item AND Confirmado=0;
            SELECT @Despues=(SELECT Item AS item, Confirmado AS confirmado, IdEquipo AS idEquipo, IdUsuarioConfirma AS usuario, FechaConfirmacion AS fecha FROM GiraChecklist WHERE IdGira=@IdGira AND Item=@Item FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        END
        ELSE IF @Operacion='Iniciar'
        BEGIN
            IF @Estado<>'Planificada' THROW 50001, 'La gira ya no puede iniciarse por su estado actual.', 1;
            IF @Tipo='Instalacion'
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM GiraChecklist WHERE IdGira=@IdGira)
                    THROW 50001, 'El checklist de instalación debe estar registrado antes de iniciar.', 1;
                DECLARE @Pendientes NVARCHAR(2048);
                SELECT @Pendientes=STRING_AGG(CONVERT(NVARCHAR(MAX),Item),N', ') WITHIN GROUP (ORDER BY Item)
                FROM GiraChecklist WHERE IdGira=@IdGira AND Obligatorio=1 AND Confirmado=0;
                IF @Pendientes IS NOT NULL
                BEGIN
                    SET @Pendientes=CONCAT(N'Pendientes para iniciar: ', @Pendientes);
                    THROW 50001, @Pendientes, 1;
                END;
            END;
            SELECT @Antes=(SELECT Estado AS estado, FechaSalidaReal AS fechaSalidaReal
                FROM Gira WHERE IdGira=@IdGira FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);
            UPDATE Gira SET Estado='En curso', FechaSalidaReal=SYSUTCDATETIME() WHERE IdGira=@IdGira;
            SELECT @Despues=(SELECT Estado AS estado, FechaSalidaReal AS fechaSalidaReal
                FROM Gira WHERE IdGira=@IdGira FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);
        END
        ELSE IF @Operacion='Llegada'
        BEGIN
            IF @Estado<>'En curso' THROW 50001, 'La gira debe estar en curso para marcar la llegada.', 1;
            IF NOT EXISTS (SELECT 1 FROM GiraCliente WHERE IdGira=@IdGira AND IdGiraCliente=@IdGiraCliente)
                THROW 50001, 'La parada no pertenece a esta gira.', 1;
            SELECT @Antes=(SELECT IdGiraCliente AS parada, FechaLlegada AS fechaLlegada FROM GiraCliente WHERE IdGiraCliente=@IdGiraCliente FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            UPDATE GiraCliente SET FechaLlegada=COALESCE(FechaLlegada,SYSUTCDATETIME()) WHERE IdGiraCliente=@IdGiraCliente;
            SELECT @Despues=(SELECT IdGiraCliente AS parada, FechaLlegada AS fechaLlegada FROM GiraCliente WHERE IdGiraCliente=@IdGiraCliente FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        END
        ELSE IF @Operacion='Regreso'
        BEGIN
            IF @Estado<>'En curso' THROW 50001, 'La gira debe estar en curso para registrar el regreso.', 1;
            SELECT @Antes=(SELECT IdUsuario AS tecnico, FechaRegreso AS fechaRegreso FROM GiraTecnico WHERE IdGira=@IdGira AND IdUsuario=@IdUsuario FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
            UPDATE GiraTecnico SET FechaRegreso=COALESCE(FechaRegreso,SYSUTCDATETIME()) WHERE IdGira=@IdGira AND IdUsuario=@IdUsuario;
            SELECT @Despues=(SELECT IdUsuario AS tecnico, FechaRegreso AS fechaRegreso FROM GiraTecnico WHERE IdGira=@IdGira AND IdUsuario=@IdUsuario FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        END
        ELSE THROW 50001, 'La operación de gira no es válida.', 1;
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Antes) AS antes,JSON_QUERY(@Despues) AS despues FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT Auditoria(IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle)
        VALUES (@IdUsuario,'Giras','Gira',@IdGira,@Operacion,@Detalle);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK;
        THROW;
    END CATCH
END;
