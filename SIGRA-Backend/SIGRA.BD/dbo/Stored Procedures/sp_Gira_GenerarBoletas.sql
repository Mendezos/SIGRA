CREATE PROCEDURE [dbo].[sp_Gira_GenerarBoletas]
    @IdGiraCliente INT, @IdTecnico INT, @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT=0 THROW 50001, 'La generación de boletas requiere una transacción.', 1;
    DECLARE @IdGira INT, @IdCliente INT;
    SELECT @IdGira=IdGira, @IdCliente=IdCliente FROM GiraCliente WHERE IdGiraCliente=@IdGiraCliente;
    IF @IdGira IS NULL THROW 50001, 'La parada no existe.', 1;
        EXEC sp_Ticket_Bloquear;
        DECLARE @IdEquipo INT, @IdTicket INT, @Existente INT, @Datos NVARCHAR(MAX), @Equipos NVARCHAR(MAX),
                @Empresa NVARCHAR(150), @Contacto NVARCHAR(150), @Telefono NVARCHAR(20), @Correo NVARCHAR(150),
                @Marca NVARCHAR(100), @Modelo NVARCHAR(100), @NumeroSerie NVARCHAR(50), @Categoria NVARCHAR(100),
                @Tipo NVARCHAR(30), @Especialidad NVARCHAR(30), @Solicitud UNIQUEIDENTIFIER;
        SELECT @Empresa=Empresa, @Contacto=COALESCE(NULLIF(Contacto,''), Empresa),
               @Telefono=COALESCE(NULLIF(Telefono,''),'Sin teléfono'), @Correo=Correo
        FROM Cliente WHERE IdCliente=@IdCliente;
        DECLARE equipos CURSOR LOCAL FAST_FORWARD FOR
            SELECT e.IdEquipo, e.NumeroSerie, m.Marca, m.Modelo, cat.Nombre
            FROM GiraClienteEquipo gce JOIN Equipo e ON e.IdEquipo=gce.IdEquipo
            JOIN ModeloEquipo m ON m.IdModelo=e.IdModelo JOIN CategoriaEquipo cat ON cat.IdCategoria=m.IdCategoria
            WHERE gce.IdGiraCliente=@IdGiraCliente AND gce.IdTicket IS NULL AND gce.IdTicketExistente IS NULL;
        OPEN equipos;
        FETCH NEXT FROM equipos INTO @IdEquipo, @NumeroSerie, @Marca, @Modelo, @Categoria;
        WHILE @@FETCH_STATUS=0
        BEGIN
            SET @Existente = NULL;
            SELECT TOP (1) @Existente=t.IdTicket FROM TicketEquipo te JOIN Ticket t ON t.IdTicket=te.IdTicket
            WHERE te.IdEquipo=@IdEquipo AND t.Activo=1 AND t.Estado IN ('Creada','Asignada','En proceso')
            ORDER BY t.IdTicket;
            IF @Existente IS NOT NULL
                UPDATE GiraClienteEquipo SET IdTicketExistente=@Existente WHERE IdGiraCliente=@IdGiraCliente AND IdEquipo=@IdEquipo;
            ELSE
            BEGIN
                SET @Solicitud=NEWID();
                SET @Tipo=CASE WHEN @Categoria LIKE '%repetidor%' THEN N'Repetidora'
                               WHEN @Categoria LIKE '%móvil%' OR @Categoria LIKE '%movil%' THEN N'Móvil'
                               WHEN @Categoria LIKE '%base%' THEN N'Base' ELSE N'Portátil' END;
                SET @Especialidad=CASE WHEN @Tipo=N'Repetidora' THEN N'Repetidoras' ELSE N'Radios' END;
                SET @Equipos=(SELECT @NumeroSerie AS numeroSerie, @Marca AS marca, @Modelo AS modelo, @Tipo AS tipo,
                    @Especialidad AS especialidad, N'Mantenimiento preventivo programado en gira' AS problema,
                    JSON_QUERY('[]') AS accesorios FOR JSON PATH);
                SET @Datos=(SELECT @Solicitud AS solicitud, @IdCliente AS idCliente, @Empresa AS empresa,
                    @Contacto AS contacto, @Telefono AS telefono, @Correo AS correo,
                    N'Mantenimiento preventivo' AS tipoServicio, JSON_QUERY(@Equipos) AS equipos FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);
                DECLARE @Resultado TABLE (IdTicket INT);
                INSERT INTO @Resultado EXEC dbo.sp_Ticket_Registrar @Datos, @IdUsuario;
                SELECT @IdTicket=IdTicket FROM @Resultado;
                DELETE FROM @Resultado;
                EXEC dbo.sp_Ticket_AsignarInterno @IdTicket, @IdUsuario, @IdTecnico, 0, 1;
                INSERT INTO GiraTicket (IdGira, IdTicket) VALUES (@IdGira, @IdTicket);
                UPDATE GiraClienteEquipo SET IdTicket=@IdTicket WHERE IdGiraCliente=@IdGiraCliente AND IdEquipo=@IdEquipo;
            END;
            FETCH NEXT FROM equipos INTO @IdEquipo, @NumeroSerie, @Marca, @Modelo, @Categoria;
        END;
        CLOSE equipos;
        DEALLOCATE equipos;
END;