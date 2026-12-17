CREATE PROCEDURE [dbo].[sp_Gira_FormalizarExpress]
    @IdGira INT, @IdUsuario INT, @Nombre VARCHAR(150), @Objetivo NVARCHAR(1000),
    @IdVehiculo INT = NULL, @Tecnicos NVARCHAR(MAX), @ConfirmarTecnicosOcupados BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF ISJSON(@Tecnicos)<>1 THROW 50001, 'La lista de técnicos no es válida.', 1;
    DECLARE @Ids TABLE (IdUsuario INT PRIMARY KEY);
    INSERT @Ids SELECT DISTINCT TRY_CONVERT(INT,value) FROM OPENJSON(@Tecnicos) WHERE TRY_CONVERT(INT,value) IS NOT NULL;
    IF NOT EXISTS(SELECT 1 FROM @Ids) THROW 50001, 'Debe asignar al menos un técnico a la gira', 1;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Bloqueo INT,@Fecha DATE,@Estado VARCHAR(30),@Tipo VARCHAR(20),@Formalizada BIT,@Antes NVARCHAR(MAX);
        EXEC @Bloqueo=sp_getapplock @Resource='SIGRA_Gira_Crear',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
        IF @Bloqueo<0 THROW 50002, 'No se pudo reservar la planificación. Intente nuevamente.', 1;
        SELECT @Fecha=CONVERT(DATE,FechaInicioCR),@Estado=Estado,@Tipo=Tipo,@Formalizada=ExpressFormalizada
        FROM Gira WITH(UPDLOCK,HOLDLOCK) WHERE IdGira=@IdGira;
        IF @Estado IS NULL THROW 50001, 'La gira no existe.', 1;
        SELECT @Antes=(SELECT g.Nombre AS nombre,g.Objetivo AS objetivo,g.IdVehiculo AS idVehiculo,
            g.ExpressFormalizada AS formalizada,
            JSON_QUERY((SELECT gt.IdUsuario AS id FROM GiraTecnico gt WHERE gt.IdGira=g.IdGira ORDER BY gt.IdUsuario FOR JSON PATH)) AS tecnicos
            FROM Gira g WHERE g.IdGira=@IdGira FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
        IF @Tipo<>'Express' OR @Formalizada=1 OR @Estado NOT IN ('Planificada','En curso','Cerrada')
            THROW 50001, 'Esta gira no puede formalizarse por su tipo o estado.', 1;
        IF @Estado='Cerrada' AND EXISTS (
            SELECT 1 FROM @Ids i WHERE NOT EXISTS (
                SELECT 1 FROM GiraTecnico gt WHERE gt.IdGira=@IdGira AND gt.IdUsuario=i.IdUsuario))
            THROW 50001, 'No se pueden agregar técnicos a una gira cerrada.', 1;
        IF EXISTS(SELECT 1 FROM GiraTecnico gt WHERE gt.IdGira=@IdGira AND NOT EXISTS(SELECT 1 FROM @Ids i WHERE i.IdUsuario=gt.IdUsuario))
            THROW 50001, 'Conservá al técnico original para mantener las asignaciones y el historial.', 1;
        IF EXISTS(SELECT 1 FROM @Ids i LEFT JOIN Usuario u ON u.IdUsuario=i.IdUsuario LEFT JOIN Rol r ON r.IdRol=u.IdRol
                  WHERE u.IdUsuario IS NULL OR u.Activo=0 OR r.Activo=0 OR r.Nombre COLLATE Latin1_General_100_CI_AI<>'Tecnico')
            THROW 50001, 'Seleccione técnicos activos válidos.', 1;
        IF @IdVehiculo IS NOT NULL AND NOT EXISTS(SELECT 1 FROM Vehiculo WHERE IdVehiculo=@IdVehiculo AND Activo=1)
            THROW 50001, 'El vehículo seleccionado no está disponible.', 1;
        IF @IdVehiculo IS NOT NULL AND EXISTS(SELECT 1 FROM Gira WHERE IdGira<>@IdGira AND IdVehiculo=@IdVehiculo AND CONVERT(DATE,FechaInicioCR)=@Fecha AND Estado NOT IN ('Cancelada','Cerrada'))
            THROW 50001, 'Este vehículo ya está asignado a otra gira en esta fecha', 1;
        IF @ConfirmarTecnicosOcupados=0 AND EXISTS(SELECT 1 FROM GiraTecnico gt JOIN Gira g ON g.IdGira=gt.IdGira JOIN @Ids i ON i.IdUsuario=gt.IdUsuario
            WHERE g.IdGira<>@IdGira AND CONVERT(DATE,g.FechaInicioCR)=@Fecha AND g.Estado NOT IN ('Cancelada','Cerrada'))
            THROW 50003, 'Este técnico ya tiene una gira asignada en esta fecha', 1;
        UPDATE Gira SET Nombre=@Nombre,Objetivo=@Objetivo,IdVehiculo=@IdVehiculo,ExpressFormalizada=1 WHERE IdGira=@IdGira;
        INSERT GiraTecnico(IdGira,IdUsuario)
        SELECT @IdGira,i.IdUsuario FROM @Ids i WHERE NOT EXISTS(SELECT 1 FROM GiraTecnico gt WHERE gt.IdGira=@IdGira AND gt.IdUsuario=i.IdUsuario);
        DECLARE @Despues NVARCHAR(MAX)=(SELECT g.Nombre AS nombre,g.Objetivo AS objetivo,g.IdVehiculo AS idVehiculo,
            g.ExpressFormalizada AS formalizada,
            JSON_QUERY((SELECT gt.IdUsuario AS id FROM GiraTecnico gt WHERE gt.IdGira=g.IdGira ORDER BY gt.IdUsuario FOR JSON PATH)) AS tecnicos
            FROM Gira g WHERE g.IdGira=@IdGira FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Antes) AS antes,JSON_QUERY(@Despues) AS despues FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT Auditoria(IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle) VALUES(@IdUsuario,'Giras','Gira',@IdGira,'Formalizar express',@Detalle);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK;
        THROW;
    END CATCH
END;
