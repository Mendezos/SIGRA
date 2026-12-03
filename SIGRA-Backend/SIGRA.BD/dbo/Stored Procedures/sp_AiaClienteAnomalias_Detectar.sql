-- AIA-007: detecta clientes con una cantidad inusual de reportes (regla CLIENTE_ANOMALIAS: umbralTickets y periodoAnalisisDias).
-- Cuenta los reportes de cualquier tipo no cancelados de clientes activos dentro del período. Por cada cliente que alcanza el umbral crea un
-- aviso (AiaSugerencia, tipo ClienteAnomalias) con el resumen por tipo de servicio y el detalle de los reportes. Si ya hay un aviso
-- pendiente de ese cliente lo actualiza, y si ya se atendió no vuelve a avisar hasta que haya un reporte nuevo.
-- El aviso llega a la campana del vendedor o ejecutivo de cuenta del cliente; si no tiene uno activo, a los usuarios con el rol de
-- escalamiento de la regla. Pensado para llamarse a intervalos. Devuelve una fila: Candidatos, Nuevos y si la regla está activa.
CREATE PROCEDURE [dbo].[sp_AiaClienteAnomalias_Detectar]
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @IdRegla INT, @Activa BIT, @Params NVARCHAR(MAX), @Responsable NVARCHAR(100), @Umbral INT, @Dias INT, @Desde DATETIME2;
    DECLARE @Candidatos INT = 0, @Nuevos INT = 0;
    DECLARE @IdCliente INT, @Empresa NVARCHAR(150), @Cantidad INT, @IdVendedor INT;
    DECLARE @Titulo NVARCHAR(200), @Payload NVARCHAR(MAX), @Entrada NVARCHAR(MAX);
    DECLARE @IdSugerencia BIGINT, @Creada BIT, @IdUsuarioAviso INT, @ClaveUnica NVARCHAR(150), @ClaveNotif NVARCHAR(150);

    SELECT @IdRegla = IdRegla, @Activa = Activa, @Params = ParametrosJson, @Responsable = ResponsableEscalamiento
    FROM AiaRegla WHERE Codigo = 'CLIENTE_ANOMALIAS';
    IF @IdRegla IS NULL THROW 50001, N'La regla de clientes con anomalías no existe.', 1;
    SET @Umbral = TRY_CONVERT(INT, JSON_VALUE(@Params, '$.umbralTickets'));
    SET @Dias = TRY_CONVERT(INT, JSON_VALUE(@Params, '$.periodoAnalisisDias'));
    IF @Umbral IS NULL OR @Umbral < 1 OR @Dias IS NULL OR @Dias < 1
        THROW 50001, N'La regla de clientes con anomalías no tiene configurados el umbral o el período.', 1;

    IF @Activa = 0
    BEGIN
        SELECT 0 AS Candidatos, 0 AS Nuevos, CAST(0 AS BIT) AS ReglaActiva;
        RETURN;
    END;

    SET @Desde = DATEADD(DAY, -@Dias, SYSUTCDATETIME());

    CREATE TABLE #C (IdCliente INT NOT NULL PRIMARY KEY, Empresa NVARCHAR(150) NOT NULL, Cantidad INT NOT NULL, Ultima DATETIME NOT NULL);

    INSERT #C (IdCliente, Empresa, Cantidad, Ultima)
    SELECT s.IdCliente, s.Empresa, s.Cantidad, s.Ultima
    FROM (SELECT c.IdCliente, c.Empresa, COUNT(*) AS Cantidad, MAX(t.FechaRecepcion) AS Ultima
          FROM Ticket t
          INNER JOIN Cliente c ON c.IdCliente = t.IdCliente
          WHERE t.Activo = 1 AND c.Activo = 1 AND t.Estado <> 'Cancelada' AND t.FechaRecepcion >= @Desde
          GROUP BY c.IdCliente, c.Empresa
          HAVING COUNT(*) >= @Umbral) s
    WHERE NOT EXISTS (SELECT 1 FROM AiaSugerencia p
                      WHERE p.ClaveUnica = CONCAT(N'CLIENTE:', s.IdCliente) AND p.Estado <> 'Pendiente'
                        AND p.FechaCreacion >= @Desde AND p.FechaCreacion >= s.Ultima);
    SET @Candidatos = @@ROWCOUNT;

    DECLARE cClientes CURSOR LOCAL FAST_FORWARD FOR SELECT IdCliente, Empresa, Cantidad FROM #C ORDER BY IdCliente;
    OPEN cClientes;
    FETCH NEXT FROM cClientes INTO @IdCliente, @Empresa, @Cantidad;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @ClaveUnica = CONCAT(N'CLIENTE:', @IdCliente);
        SET @Titulo = CONCAT(@Empresa, N' registró ', @Cantidad, N' reportes en los últimos ', @Dias, N' días');
        SET @Entrada = CONCAT(N'Umbral configurado: ', @Umbral, N' reportes en ', @Dias, N' días.');

        SET @Payload = (SELECT @IdCliente AS idCliente, @Empresa AS empresa, @Cantidad AS cantidad, @Dias AS periodoDias, @Umbral AS umbral,
                               JSON_QUERY((SELECT t.TipoServicio AS tipoServicio, COUNT(*) AS cantidad
                                           FROM Ticket t
                                           WHERE t.IdCliente = @IdCliente AND t.Activo = 1 AND t.Estado <> 'Cancelada' AND t.FechaRecepcion >= @Desde
                                           GROUP BY t.TipoServicio ORDER BY COUNT(*) DESC FOR JSON PATH)) AS porTipo,
                               JSON_QUERY((SELECT TOP 20 t.IdTicket AS idTicket, g.NumeroBoleta AS numeroBoleta,
                                                  CONVERT(CHAR(10), DATEADD(HOUR, -6, t.FechaRecepcion), 23) AS fecha,
                                                  t.TipoServicio AS tipoServicio, t.Estado AS estado
                                           FROM Ticket t
                                           LEFT JOIN TicketGestion g ON g.IdTicket = t.IdTicket
                                           WHERE t.IdCliente = @IdCliente AND t.Activo = 1 AND t.Estado <> 'Cancelada' AND t.FechaRecepcion >= @Desde
                                           ORDER BY t.FechaRecepcion DESC FOR JSON PATH)) AS boletas
                        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

        SET @IdVendedor = (SELECT TOP 1 c.IdVendedor FROM Cliente c INNER JOIN Usuario u ON u.IdUsuario = c.IdVendedor AND u.Activo = 1
                           WHERE c.IdCliente = @IdCliente);

        EXEC sp_AiaSugerencia_Crear @Tipo = 'ClienteAnomalias', @Modulo = 'Clientes', @Entidad = 'cliente', @IdEntidad = @IdCliente,
             @Titulo = @Titulo, @Origen = 'Regla', @IdRegla = @IdRegla, @Entrada = @Entrada,
             @Sugerencia = N'Contactar al cliente para entender qué está pasando con sus equipos y definir cómo darle seguimiento.',
             @PayloadJson = @Payload, @IdUsuarioDestino = @IdVendedor, @ClaveUnica = @ClaveUnica,
             @IdSugerencia = @IdSugerencia OUTPUT, @Creada = @Creada OUTPUT;

        IF @Creada = 1
        BEGIN
            SET @Nuevos += 1;
            SET @ClaveNotif = CONCAT(N'AIA:', @IdSugerencia);
            DECLARE cAviso CURSOR LOCAL FAST_FORWARD FOR
                SELECT u.IdUsuario FROM Usuario u WHERE u.IdUsuario = @IdVendedor
                UNION ALL
                SELECT u.IdUsuario FROM Usuario u INNER JOIN Rol r ON r.IdRol = u.IdRol
                WHERE @IdVendedor IS NULL AND u.Activo = 1
                  AND r.Nombre COLLATE Latin1_General_CI_AI = @Responsable COLLATE Latin1_General_CI_AI;
            OPEN cAviso;
            FETCH NEXT FROM cAviso INTO @IdUsuarioAviso;
            WHILE @@FETCH_STATUS = 0
            BEGIN
                EXEC sp_Notificacion_Registrar @IdUsuario = @IdUsuarioAviso, @IdModulo = 10, @Titulo = @Titulo,
                     @Mensaje = N'El asistente detectó una cantidad inusual de reportes de este cliente. Revise el aviso.',
                     @Entidad = N'aviso-ia', @IdEntidad = @IdSugerencia, @EnviarCorreo = 0, @Tipo = 'AvisoIA',
                     @ClaveUnica = @ClaveNotif;
                FETCH NEXT FROM cAviso INTO @IdUsuarioAviso;
            END;
            CLOSE cAviso; DEALLOCATE cAviso;
        END;

        FETCH NEXT FROM cClientes INTO @IdCliente, @Empresa, @Cantidad;
    END;
    CLOSE cClientes; DEALLOCATE cClientes;

    SELECT @Candidatos AS Candidatos, @Nuevos AS Nuevos, CAST(1 AS BIT) AS ReglaActiva;
END;
