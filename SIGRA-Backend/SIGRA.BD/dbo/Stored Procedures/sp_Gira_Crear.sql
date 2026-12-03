CREATE PROCEDURE [dbo].[sp_Gira_Crear]
    @Nombre VARCHAR(150),
    @Tipo VARCHAR(20),
    @FechaInicio DATETIME,
    @Objetivo NVARCHAR(1000),
    @IdVehiculo INT = NULL,
    @IdCoordinador INT,
    @Tecnicos NVARCHAR(MAX),
    @ConfirmarTecnicosOcupados BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Fecha DATE = CONVERT(DATE, @FechaInicio), @IdGira INT, @Bloqueo INT;
    DECLARE @Ids TABLE (IdUsuario INT PRIMARY KEY);
    IF ISJSON(@Tecnicos) <> 1 THROW 50001, 'La lista de técnicos no es válida.', 1;
    INSERT INTO @Ids SELECT DISTINCT TRY_CONVERT(INT, value) FROM OPENJSON(@Tecnicos) WHERE TRY_CONVERT(INT, value) IS NOT NULL;
    IF NOT EXISTS (SELECT 1 FROM @Ids) THROW 50001, 'Debe asignar al menos un técnico a la gira', 1;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC @Bloqueo = sp_getapplock @Resource = 'SIGRA_Gira_Crear', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
        IF @Bloqueo < 0 THROW 50002, 'No se pudo reservar la planificación. Intentá nuevamente.', 1;
        IF EXISTS (SELECT 1 FROM @Ids i LEFT JOIN Usuario u ON u.IdUsuario = i.IdUsuario LEFT JOIN Rol r ON r.IdRol = u.IdRol
                   WHERE u.IdUsuario IS NULL OR u.Activo = 0 OR r.Activo = 0 OR r.Nombre COLLATE Latin1_General_100_CI_AI <> 'Tecnico')
            THROW 50001, 'Seleccioná técnicos activos válidos.', 1;
        IF @IdVehiculo IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Vehiculo WHERE IdVehiculo = @IdVehiculo AND Activo = 1)
            THROW 50001, 'El vehículo seleccionado no está disponible.', 1;
        IF @IdVehiculo IS NOT NULL AND EXISTS (SELECT 1 FROM Gira WHERE IdVehiculo = @IdVehiculo AND CONVERT(DATE, FechaInicio) = @Fecha AND Estado NOT IN ('Cancelada', 'Cerrada'))
            THROW 50001, 'Este vehículo ya está asignado a otra gira en esta fecha', 1;
        IF @ConfirmarTecnicosOcupados = 0 AND EXISTS (
            SELECT 1 FROM GiraTecnico gt JOIN Gira g ON g.IdGira = gt.IdGira JOIN @Ids i ON i.IdUsuario = gt.IdUsuario
            WHERE CONVERT(DATE, g.FechaInicio) = @Fecha AND g.Estado NOT IN ('Cancelada', 'Cerrada'))
            THROW 50003, 'Este técnico ya tiene una gira asignada en esta fecha', 1;
        INSERT INTO Gira (Nombre, FechaInicio, Estado, Tipo, Objetivo, IdVehiculo, IdCoordinador)
        VALUES (@Nombre, @FechaInicio, 'Planificada', @Tipo, @Objetivo, @IdVehiculo, @IdCoordinador);
        SET @IdGira = SCOPE_IDENTITY();
        INSERT INTO GiraTecnico (IdGira, IdUsuario) SELECT @IdGira, IdUsuario FROM @Ids;
        IF @Tipo = 'Instalacion'
            INSERT INTO GiraChecklist (IdGira, Item)
            SELECT @IdGira, Item FROM (VALUES (N'Repetidora'), (N'Duplexor'), (N'Cable'),
                (N'Antena'), (N'Conectores'), (N'Batería'), (N'Herramientas')) AS items(Item);
        DECLARE @Despues NVARCHAR(MAX) = (SELECT @Nombre AS nombre, @Tipo AS tipo, @FechaInicio AS fechaInicio,
            @Objetivo AS objetivo, @IdVehiculo AS idVehiculo, JSON_QUERY(@Tecnicos) AS tecnicos FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);
        DECLARE @Detalle NVARCHAR(MAX) = (SELECT JSON_QUERY(@Despues) AS despues FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT INTO Auditoria (IdUsuario, Modulo, Entidad, IdEntidad, Accion, Detalle)
        VALUES (@IdCoordinador, 'Giras', 'Gira', @IdGira, 'Crear', @Detalle);
        COMMIT;
        SELECT @IdGira;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH
END;
