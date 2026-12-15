CREATE PROCEDURE [dbo].[sp_Gira_Cerrar]
    @IdGira INT, @IdUsuario INT, @ConfirmarBoletasPendientes BIT,
    @ConfirmarRegresosPendientes BIT, @ExcepcionRegreso NVARCHAR(500) = NULL,
    @Observaciones NVARCHAR(2000) = NULL, @Incidentes NVARCHAR(2000) = NULL,
    @AtencionAdicional NVARCHAR(2000) = NULL, @SalidaManual DATETIME2 = NULL,
    @RegresoManual DATETIME2 = NULL, @Ventas NVARCHAR(MAX) = N'[]', @ConfirmarSinStock BIT = 0,
    @MotivoBoletasAbiertas NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @Estado VARCHAR(30), @Salida DATETIME2, @Regreso DATETIME2=COALESCE(@RegresoManual,SYSUTCDATETIME()),
                @Pendientes INT, @SinRegreso INT, @Minutos INT;
        SELECT @Estado=Estado, @Salida=COALESCE(@SalidaManual,FechaSalidaReal)
        FROM Gira WITH (UPDLOCK,HOLDLOCK) WHERE IdGira=@IdGira;
        IF @Estado IS NULL THROW 50001, 'La gira no existe.', 1;
        IF @Estado<>'En curso' THROW 50001, 'Solo se puede cerrar una gira en curso.', 1;
        IF @Salida IS NULL THROW 50001, 'Registre la hora de salida de la gira.', 1;
        IF @Regreso<@Salida THROW 50001, 'La hora de regreso no puede ser anterior a la salida.', 1;
        DECLARE @Antes NVARCHAR(MAX)=(SELECT Estado AS estado,FechaSalidaReal AS fechaSalidaReal,FechaRegresoReal AS fechaRegresoReal
            FROM Gira WHERE IdGira=@IdGira FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES);
        SELECT @SinRegreso=COUNT(*) FROM GiraTecnico WHERE IdGira=@IdGira AND FechaRegreso IS NULL;
        IF @SinRegreso>0 AND @ConfirmarRegresosPendientes=0
            THROW 50004, 'Aún hay técnicos sin marcar su regreso. Confirme que todos estén de vuelta o registre la excepción.', 1;
        IF @SinRegreso>0 AND NULLIF(LTRIM(RTRIM(@ExcepcionRegreso)),'') IS NULL
            THROW 50001, 'Ingrese la excepción para cerrar la gira sin todos los regresos registrados.', 1;
        SELECT @Pendientes=COUNT(*) FROM Ticket t
        WHERE t.Activo=1 AND t.Estado NOT IN ('Cerrada','Cancelada')
          AND (EXISTS (SELECT 1 FROM GiraTicket x WHERE x.IdGira=@IdGira AND x.IdTicket=t.IdTicket)
               OR EXISTS (SELECT 1 FROM GiraCliente gc JOIN GiraClienteEquipo e ON e.IdGiraCliente=gc.IdGiraCliente
                          WHERE gc.IdGira=@IdGira AND e.IdTicketExistente=t.IdTicket));
        IF @Pendientes>0 AND @ConfirmarBoletasPendientes=0
            THROW 50003, 'La gira tiene boletas sin cerrar. Ciérrelas antes o indique el motivo para cerrar la gira con boletas pendientes de seguimiento.', 1;
        IF @Pendientes>0 AND LEN(LTRIM(RTRIM(ISNULL(@MotivoBoletasAbiertas, N'')))) < 10
            THROW 50001, 'Indique el motivo (al menos 10 caracteres) para cerrar la gira con boletas abiertas.', 1;
        EXEC dbo.sp_Gira_RegistrarVentas @IdGira,@IdUsuario,@Ventas,@ConfirmarSinStock;
        SELECT @Minutos=COALESCE(SUM(MinutosEstimados),0) FROM GiraCliente WHERE IdGira=@IdGira;
        UPDATE Gira SET Estado='Cerrada', FechaSalidaReal=@Salida, FechaRegresoReal=@Regreso,
            SalidaIngresadaManual=CASE WHEN @SalidaManual IS NULL THEN 0 ELSE 1 END,
            RegresoIngresadoManual=CASE WHEN @RegresoManual IS NULL THEN 0 ELSE 1 END,
            MinutosEstimadosCierre=@Minutos, ObservacionesCierre=@Observaciones, IncidentesCierre=@Incidentes,
            AtencionAdicional=@AtencionAdicional, ExcepcionRegreso=CASE WHEN @SinRegreso>0 THEN @ExcepcionRegreso ELSE NULL END,
            MotivoBoletasAbiertas=CASE WHEN @Pendientes>0 THEN LTRIM(RTRIM(@MotivoBoletasAbiertas)) ELSE NULL END
        WHERE IdGira=@IdGira;
        DECLARE @Despues NVARCHAR(MAX)=(SELECT 'Cerrada' AS estado,
            @Pendientes AS boletasPendientes,@MotivoBoletasAbiertas AS motivoBoletasAbiertas,@SinRegreso AS tecnicosSinRegreso,@ExcepcionRegreso AS excepcionRegreso,
            @Salida AS salida,@Regreso AS regreso,@Minutos AS minutosEstimados,
            @Observaciones AS observaciones,@Incidentes AS incidentes,@AtencionAdicional AS atencionAdicional,
            JSON_QUERY((SELECT IdCliente,IdEquipo,Cantidad,Monto,Estado FROM GiraVenta WHERE IdGira=@IdGira FOR JSON PATH)) AS ventas
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);
        DECLARE @Detalle NVARCHAR(MAX)=(SELECT JSON_QUERY(@Antes) AS antes,JSON_QUERY(@Despues) AS despues FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
        INSERT Auditoria (IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle)
        VALUES (@IdUsuario,'Giras','Gira',@IdGira,'Cerrar',@Detalle);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK;
        THROW;
    END CATCH
END;
