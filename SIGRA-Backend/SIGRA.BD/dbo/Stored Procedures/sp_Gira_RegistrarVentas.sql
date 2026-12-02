CREATE PROCEDURE [dbo].[sp_Gira_RegistrarVentas]
    @IdGira INT, @IdUsuario INT, @Ventas NVARCHAR(MAX), @ConfirmarSinStock BIT
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT=0 THROW 50001, 'Las ventas requieren una operación transaccional.', 1;
    IF ISJSON(@Ventas)<>1 THROW 50001, 'La lista de ventas no es válida.', 1;
    DECLARE @Datos TABLE (Fila INT PRIMARY KEY, IdCliente INT, IdEquipo INT, Cantidad INT, Monto DECIMAL(14,2));
    INSERT @Datos(Fila,IdCliente,IdEquipo,Cantidad,Monto)
    SELECT CONVERT(INT,j.[key]),TRY_CONVERT(INT,JSON_VALUE(j.value,'$.idCliente')),
        TRY_CONVERT(INT,JSON_VALUE(j.value,'$.idEquipo')),TRY_CONVERT(INT,JSON_VALUE(j.value,'$.cantidad')),
        TRY_CONVERT(DECIMAL(14,2),JSON_VALUE(j.value,'$.monto'))
    FROM OPENJSON(@Ventas) j;
    IF EXISTS(SELECT 1 FROM @Datos d WHERE d.IdCliente IS NULL OR d.IdEquipo IS NULL OR d.Cantidad IS NULL OR d.Cantidad<=0
        OR d.Monto IS NULL OR d.Monto<=0 OR NOT EXISTS(SELECT 1 FROM GiraCliente gc WHERE gc.IdGira=@IdGira AND gc.IdCliente=d.IdCliente))
        THROW 50001, 'Revise el cliente, equipo, cantidad y monto de cada venta.', 1;
    IF EXISTS(SELECT 1 FROM @Datos d WHERE NOT EXISTS(SELECT 1 FROM Equipo e WHERE e.IdEquipo=d.IdEquipo))
        THROW 50001, 'Uno de los equipos de la venta no existe.', 1;

    DECLARE @IdEquipo INT,@Solicitado INT,@Disponible INT,@Estado VARCHAR(30),@Propietario VARCHAR(100);
    DECLARE stock CURSOR LOCAL FAST_FORWARD FOR SELECT IdEquipo,SUM(Cantidad) FROM @Datos GROUP BY IdEquipo ORDER BY IdEquipo;
    OPEN stock;
    FETCH NEXT FROM stock INTO @IdEquipo,@Solicitado;
    WHILE @@FETCH_STATUS=0
    BEGIN
        SELECT @Disponible=Cantidad,@Estado=Estado,@Propietario=Propietario FROM Equipo WITH (UPDLOCK,HOLDLOCK) WHERE IdEquipo=@IdEquipo;
        IF (@Estado<>'Disponible' OR @Propietario='Cliente' OR @Disponible<@Solicitado) AND @ConfirmarSinStock=0
            THROW 50005, 'No hay stock disponible para todas las ventas. ¿Desea continuar con las ventas sin stock pendientes de confirmar disponibilidad?', 1;
        FETCH NEXT FROM stock INTO @IdEquipo,@Solicitado;
    END;
    CLOSE stock;
    DEALLOCATE stock;
    DECLARE @IdCliente INT,@Cantidad INT,@Monto DECIMAL(14,2),@EstadoVenta VARCHAR(40),@Observacion VARCHAR(MAX);
    DECLARE ventas CURSOR LOCAL FAST_FORWARD FOR SELECT IdCliente,IdEquipo,Cantidad,Monto FROM @Datos ORDER BY Fila;
    OPEN ventas;
    FETCH NEXT FROM ventas INTO @IdCliente,@IdEquipo,@Cantidad,@Monto;
    WHILE @@FETCH_STATUS=0
    BEGIN
        SELECT @Disponible=Cantidad,@Estado=Estado,@Propietario=Propietario FROM Equipo WHERE IdEquipo=@IdEquipo;
        SET @EstadoVenta=CASE WHEN @Estado='Disponible' AND @Propietario<>'Cliente' AND @Disponible>=@Cantidad THEN 'Confirmada' ELSE 'Pendiente disponibilidad' END;
        IF @EstadoVenta='Confirmada'
        BEGIN
            UPDATE Equipo SET Cantidad=Cantidad-@Cantidad WHERE IdEquipo=@IdEquipo;
            SET @Observacion=CONCAT('Venta registrada en gira GIR-',@IdGira,'.');
            INSERT MovimientoInventario(IdEquipo,IdUsuario,TipoMovimiento,EstadoAnterior,EstadoNuevo,Observacion,Cantidad,Fecha)
            VALUES(@IdEquipo,@IdUsuario,'Venta',@Estado,@Estado,@Observacion,@Cantidad,GETUTCDATE());
        END;
        INSERT GiraVenta(IdGira,IdCliente,IdEquipo,Cantidad,Monto,Estado,IdUsuario)
        VALUES(@IdGira,@IdCliente,@IdEquipo,@Cantidad,@Monto,@EstadoVenta,@IdUsuario);
        FETCH NEXT FROM ventas INTO @IdCliente,@IdEquipo,@Cantidad,@Monto;
    END;
    CLOSE ventas;
    DEALLOCATE ventas;
END;
