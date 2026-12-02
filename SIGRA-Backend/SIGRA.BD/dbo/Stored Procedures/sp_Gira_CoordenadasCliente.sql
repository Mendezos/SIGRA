CREATE PROCEDURE [dbo].[sp_Gira_CoordenadasCliente]
    @IdGira INT, @IdGiraCliente INT, @IdUsuario INT, @Latitud DECIMAL(9,6), @Longitud DECIMAL(9,6)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @Latitud NOT BETWEEN -90 AND 90 OR @Longitud NOT BETWEEN -180 AND 180
        THROW 50001, 'Ingresá coordenadas válidas.', 1;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Estado VARCHAR(30), @IdCliente INT, @Antes NVARCHAR(MAX), @Despues NVARCHAR(MAX);
        SELECT @Estado=Estado FROM Gira WITH (UPDLOCK,HOLDLOCK) WHERE IdGira=@IdGira;
        IF @Estado IS NULL OR @Estado<>'Planificada' THROW 50001, 'La planificación de esta gira no admite cambios.', 1;
        SELECT @IdCliente=IdCliente FROM GiraCliente WHERE IdGira=@IdGira AND IdGiraCliente=@IdGiraCliente;
        IF @IdCliente IS NULL THROW 50001, 'La parada no pertenece a esta gira.', 1;
        SELECT @Antes=(SELECT IdCliente AS idCliente,Latitud AS latitud,Longitud AS longitud FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
        FROM Cliente WITH (UPDLOCK,HOLDLOCK) WHERE IdCliente=@IdCliente;
        UPDATE Cliente SET Latitud=@Latitud,Longitud=@Longitud WHERE IdCliente=@IdCliente;
        SET @Despues=(SELECT @IdCliente AS idCliente,@Latitud AS latitud,@Longitud AS longitud FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Antes) AS antes,JSON_QUERY(@Despues) AS despues FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT Auditoria(IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle)
        VALUES(@IdUsuario,'Giras','Gira',@IdGira,'Coordenadas cliente',@Detalle);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK;
        THROW;
    END CATCH
END;
