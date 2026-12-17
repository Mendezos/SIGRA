CREATE PROCEDURE [dbo].[sp_Gira_Crear]
    @Nombre VARCHAR(150),
    @Tipo VARCHAR(20),
    @FechaInicio DATETIME,
    @Objetivo NVARCHAR(1000),
    @IdVehiculo INT = NULL,
    @IdCoordinador INT,
    @Tecnicos NVARCHAR(MAX),
    @ConfirmarTecnicosOcupados BIT = 0,
    @SitioInstalacion NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Fecha DATE = CONVERT(DATE, @FechaInicio), @IdGira INT, @Bloqueo INT;
    DECLARE @NombreSitio NVARCHAR(4000), @Latitud DECIMAL(9,6), @Longitud DECIMAL(9,6), @PropiedadRadifax BIT,
            @Resultado NVARCHAR(4000), @ReferenciaAnalisis NVARCHAR(4000), @ReferenciaPermiso NVARCHAR(4000),
            @IdGiraPrevia INT, @IdEquipoPrevio INT;
    DECLARE @Ids TABLE (IdUsuario INT PRIMARY KEY);
    IF ISJSON(@Tecnicos) <> 1 THROW 50001, 'La lista de técnicos no es válida.', 1;
    INSERT INTO @Ids SELECT DISTINCT TRY_CONVERT(INT, value) FROM OPENJSON(@Tecnicos) WHERE TRY_CONVERT(INT, value) IS NOT NULL;
    IF NOT EXISTS (SELECT 1 FROM @Ids) THROW 50001, 'Debe asignar al menos un técnico a la gira', 1;
    BEGIN TRY
        BEGIN TRANSACTION;
        EXEC @Bloqueo = sp_getapplock @Resource = 'SIGRA_Gira_Crear', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
        IF @Bloqueo < 0 THROW 50002, 'No se pudo reservar la planificación. Intente nuevamente.', 1;
        IF @Tipo = 'Instalacion'
        BEGIN
            IF COALESCE(ISJSON(@SitioInstalacion), 0) <> 1 THROW 50001, 'Indique el sitio de instalación.', 1;
            SELECT @NombreSitio = NULLIF(TRIM(JSON_VALUE(@SitioInstalacion, '$.nombre')), N''),
                   @Latitud = TRY_CONVERT(DECIMAL(9,6), JSON_VALUE(@SitioInstalacion, '$.latitud')),
                   @Longitud = TRY_CONVERT(DECIMAL(9,6), JSON_VALUE(@SitioInstalacion, '$.longitud')),
                   @PropiedadRadifax = CASE JSON_VALUE(@SitioInstalacion, '$.propiedadRadifax') WHEN 'true' THEN 1 WHEN 'false' THEN 0 END,
                   @Resultado = JSON_VALUE(@SitioInstalacion, '$.resultadoCobertura'),
                   @ReferenciaAnalisis = NULLIF(TRIM(JSON_VALUE(@SitioInstalacion, '$.referenciaAnalisis')), N''),
                   @ReferenciaPermiso = NULLIF(TRIM(JSON_VALUE(@SitioInstalacion, '$.referenciaPermiso')), N'');
            IF @NombreSitio IS NULL OR LEN(@NombreSitio)>150 OR @PropiedadRadifax IS NULL
                THROW 50001, 'Indique el nombre del sitio y si el terreno pertenece a Radifax.', 1;
            IF @Latitud IS NULL OR @Latitud NOT BETWEEN -90 AND 90 OR @Longitud IS NULL OR @Longitud NOT BETWEEN -180 AND 180
                THROW 50001, 'Ingrese una latitud y longitud válidas para el sitio.', 1;
            IF @Resultado = 'Desfavorable' THROW 50001, 'El punto no tiene cobertura viable. Seleccione otra ubicación.', 1;

            SELECT TOP (1) @IdGiraPrevia = IdGira, @IdEquipoPrevio = IdEquipo
            FROM dbo.vw_GiraInstalacionesPrevias
            WHERE Latitud = @Latitud AND Longitud = @Longitud
            ORDER BY CASE WHEN IdGira IS NOT NULL THEN 0 ELSE 1 END, FechaAntecedente DESC, IdGira DESC, IdEquipo DESC;
            IF @IdGiraPrevia IS NULL AND @IdEquipoPrevio IS NULL
                AND (COALESCE(@Resultado, N'') <> N'Favorable' OR @ReferenciaAnalisis IS NULL)
                THROW 50001, 'Para un sitio nuevo, registre un análisis de cobertura favorable y su referencia.', 1;
            IF @IdGiraPrevia IS NOT NULL OR @IdEquipoPrevio IS NOT NULL SET @ReferenciaAnalisis = NULL;
            IF @PropiedadRadifax = 1 SET @ReferenciaPermiso = NULL;
            IF LEN(@ReferenciaAnalisis)>300 OR LEN(@ReferenciaPermiso)>300
                THROW 50001, 'Use hasta 300 caracteres en cada referencia.', 1;
        END;
        IF EXISTS (SELECT 1 FROM @Ids i LEFT JOIN Usuario u ON u.IdUsuario = i.IdUsuario LEFT JOIN Rol r ON r.IdRol = u.IdRol
                   WHERE u.IdUsuario IS NULL OR u.Activo = 0 OR r.Activo = 0 OR r.Nombre COLLATE Latin1_General_100_CI_AI <> 'Tecnico')
            THROW 50001, 'Seleccione técnicos activos válidos.', 1;
        IF @IdVehiculo IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Vehiculo WHERE IdVehiculo = @IdVehiculo AND Activo = 1)
            THROW 50001, 'El vehículo seleccionado no está disponible.', 1;
        IF @IdVehiculo IS NOT NULL AND EXISTS (SELECT 1 FROM Gira WHERE IdVehiculo = @IdVehiculo AND CONVERT(DATE, FechaInicioCR) = @Fecha AND Estado NOT IN ('Cancelada', 'Cerrada'))
            THROW 50001, 'Este vehículo ya está asignado a otra gira en esta fecha', 1;
        IF @ConfirmarTecnicosOcupados = 0 AND EXISTS (
            SELECT 1 FROM GiraTecnico gt JOIN Gira g ON g.IdGira = gt.IdGira JOIN @Ids i ON i.IdUsuario = gt.IdUsuario
            WHERE CONVERT(DATE, g.FechaInicioCR) = @Fecha AND g.Estado NOT IN ('Cancelada', 'Cerrada'))
            THROW 50003, 'Este técnico ya tiene una gira asignada en esta fecha', 1;
        INSERT INTO Gira (Nombre, FechaInicio, Estado, Tipo, Objetivo, IdVehiculo, IdCoordinador)
        VALUES (@Nombre, @FechaInicio, 'Planificada', @Tipo, @Objetivo, @IdVehiculo, @IdCoordinador);
        SET @IdGira = SCOPE_IDENTITY();
        INSERT INTO GiraTecnico (IdGira, IdUsuario) SELECT @IdGira, IdUsuario FROM @Ids;
        IF @Tipo = 'Instalacion'
        BEGIN
            INSERT INTO dbo.GiraSitioInstalacion
                (IdGira, NombreSitio, Latitud, Longitud, PropiedadRadifax, ReferenciaAnalisis, ReferenciaPermiso, IdGiraPrevia, IdEquipoPrevio)
            VALUES (@IdGira, @NombreSitio, @Latitud, @Longitud, @PropiedadRadifax, @ReferenciaAnalisis, @ReferenciaPermiso, @IdGiraPrevia, @IdEquipoPrevio);
            INSERT INTO GiraChecklist (IdGira, Item)
            SELECT @IdGira, Item FROM (VALUES (N'Repetidora'), (N'Duplexor'), (N'Cable'),
                (N'Antena'), (N'Conectores'), (N'Batería'), (N'Herramientas')) AS items(Item);
        END;
        DECLARE @Despues NVARCHAR(MAX) = (SELECT @Nombre AS nombre, @Tipo AS tipo, @FechaInicio AS fechaInicio,
            @Objetivo AS objetivo, @IdVehiculo AS idVehiculo, JSON_QUERY(@Tecnicos) AS tecnicos,
            @NombreSitio AS sitioInstalacion, @Latitud AS latitud, @Longitud AS longitud,
            @IdGiraPrevia AS idGiraPrevia, @IdEquipoPrevio AS idEquipoPrevio
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);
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
