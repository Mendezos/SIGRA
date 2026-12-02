CREATE PROCEDURE [dbo].[sp_Gira_OrdenarParadas]
    @IdGira INT, @IdUsuario INT, @Orden NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF ISJSON(@Orden) <> 1 THROW 50001, 'El orden de las paradas no es válido.', 1;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Estado VARCHAR(30);
        SELECT @Estado=Estado FROM Gira WITH (UPDLOCK,HOLDLOCK) WHERE IdGira=@IdGira;
        IF @Estado IS NULL THROW 50001, 'La gira no existe.', 1;
        IF @Estado <> 'Planificada' THROW 50001, 'La planificación de esta gira no admite cambios.', 1;
        DECLARE @Paradas TABLE (Posicion INT PRIMARY KEY, IdGiraCliente INT UNIQUE);
        INSERT INTO @Paradas (Posicion,IdGiraCliente)
        SELECT CONVERT(INT,[key])+1,TRY_CONVERT(INT,value) FROM OPENJSON(@Orden);
        IF NOT EXISTS (SELECT 1 FROM @Paradas) THROW 50001, 'Debe agregar al menos un cliente antes de definir el orden de visita', 1;
        IF (SELECT COUNT(*) FROM @Paradas) <> (SELECT COUNT(*) FROM GiraCliente WHERE IdGira=@IdGira)
           OR EXISTS (SELECT 1 FROM @Paradas p LEFT JOIN GiraCliente gc ON gc.IdGiraCliente=p.IdGiraCliente AND gc.IdGira=@IdGira WHERE gc.IdGiraCliente IS NULL)
            THROW 50002, 'La lista de paradas cambió. Actualizá la gira e intentá nuevamente.', 1;
        DECLARE @Antes NVARCHAR(MAX)=(SELECT IdGiraCliente AS id, OrdenVisita AS orden FROM GiraCliente WHERE IdGira=@IdGira ORDER BY OrdenVisita, IdGiraCliente FOR JSON PATH);
        UPDATE gc SET OrdenVisita=p.Posicion FROM GiraCliente gc JOIN @Paradas p ON p.IdGiraCliente=gc.IdGiraCliente;
        DECLARE @Despues NVARCHAR(MAX)=(SELECT IdGiraCliente AS id, OrdenVisita AS orden
            FROM GiraCliente WHERE IdGira=@IdGira ORDER BY OrdenVisita, IdGiraCliente FOR JSON PATH);
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Antes) AS antes,JSON_QUERY(@Despues) AS despues FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
        INSERT Auditoria (IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle)
        VALUES (@IdUsuario,'Giras','Gira',@IdGira,'Ordenar paradas',@Detalle);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH
END;
