-- AIA-005: detecta equipos con fallas repetidas (reglas FALLAS_REPETIDAS_SERIE: umbralFallas y periodoAnalisisDias). Cuenta los reportes
-- de Reparación o Garantía por número de serie dentro del período; los mantenimientos e instalaciones no cuentan. Los reportes
-- cancelados tampoco.
-- Por cada equipo que alcanza el umbral crea un aviso (AiaSugerencia, tipo FallaRepetida) con el detalle de las fallas. Si ya hay un aviso
-- pendiente de ese equipo lo actualiza en lugar de crear otro, y si ya se decidió sobre él no vuelve a avisar hasta que haya una falla nueva.
-- Cada aviso nuevo llega a la campana de los usuarios con el rol de escalamiento de la regla (sin correo).
-- Pensado para llamarse a intervalos (el backend lo programa). Devuelve una fila: Candidatos, Nuevos y si la regla está activa.
CREATE PROCEDURE [dbo].[sp_AiaFallas_Detectar]
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @IdRegla INT, @Activa BIT, @Params NVARCHAR(MAX), @Responsable NVARCHAR(100), @Umbral INT, @Dias INT, @Desde DATETIME2;
    DECLARE @Candidatos INT = 0, @Nuevos INT = 0;
    DECLARE @Serie NVARCHAR(50), @IdEquipo INT, @IdTicket INT, @Cantidad INT;
    DECLARE @Entidad VARCHAR(30), @IdEntidad INT, @Titulo NVARCHAR(200), @Payload NVARCHAR(MAX), @Entrada NVARCHAR(MAX);
    DECLARE @IdSugerencia BIGINT, @Creada BIT, @IdUsuarioAviso INT, @ClaveUnica NVARCHAR(150), @ClaveNotif NVARCHAR(150);

    SELECT @IdRegla = IdRegla, @Activa = Activa, @Params = ParametrosJson, @Responsable = ResponsableEscalamiento
    FROM AiaRegla WHERE Codigo = 'FALLAS_REPETIDAS_SERIE';
    IF @IdRegla IS NULL THROW 50001, N'La regla de fallas repetidas no existe.', 1;
    SET @Umbral = TRY_CONVERT(INT, JSON_VALUE(@Params, '$.umbralFallas'));
    SET @Dias = TRY_CONVERT(INT, JSON_VALUE(@Params, '$.periodoAnalisisDias'));
    IF @Umbral IS NULL OR @Umbral < 1 OR @Dias IS NULL OR @Dias < 1
        THROW 50001, N'La regla de fallas repetidas no tiene configurados el umbral o el período.', 1;

    IF @Activa = 0
    BEGIN
        SELECT 0 AS Candidatos, 0 AS Nuevos, CAST(0 AS BIT) AS ReglaActiva;
        RETURN;
    END;

    SET @Desde = DATEADD(DAY, -@Dias, SYSUTCDATETIME());

    CREATE TABLE #F (Serie NVARCHAR(50) NOT NULL PRIMARY KEY, IdEquipo INT NULL, IdTicketUltimo INT NOT NULL, Cantidad INT NOT NULL, Ultima DATETIME NOT NULL);

    INSERT #F (Serie, IdEquipo, IdTicketUltimo, Cantidad, Ultima)
    SELECT s.Serie, eq.IdEquipo, s.IdTicketUltimo, s.Cantidad, s.Ultima
    FROM (SELECT UPPER(LTRIM(RTRIM(te.NumeroSerie))) AS Serie, COUNT(DISTINCT t.IdTicket) AS Cantidad,
                 MAX(t.FechaRecepcion) AS Ultima, MAX(t.IdTicket) AS IdTicketUltimo
          FROM Ticket t
          INNER JOIN TicketEquipo te ON te.IdTicket = t.IdTicket
          WHERE t.Activo = 1 AND t.Estado <> 'Cancelada'
            AND t.TipoServicio COLLATE Latin1_General_CI_AI IN (N'Reparacion', N'Garantia')
            AND t.FechaRecepcion >= @Desde
            AND NULLIF(LTRIM(RTRIM(te.NumeroSerie)), N'') IS NOT NULL
          GROUP BY UPPER(LTRIM(RTRIM(te.NumeroSerie)))
          HAVING COUNT(DISTINCT t.IdTicket) >= @Umbral) s
    OUTER APPLY (SELECT TOP 1 e.IdEquipo FROM Equipo e WHERE UPPER(LTRIM(RTRIM(e.NumeroSerie))) = s.Serie ORDER BY e.IdEquipo) eq
    WHERE NOT EXISTS (SELECT 1 FROM AiaSugerencia p
                      WHERE p.ClaveUnica = CONCAT(N'FALLAS:', s.Serie) AND p.Estado <> 'Pendiente'
                        AND p.FechaCreacion >= @Desde AND p.FechaCreacion >= s.Ultima);
    SET @Candidatos = @@ROWCOUNT;

    DECLARE cFallas CURSOR LOCAL FAST_FORWARD FOR SELECT Serie, IdEquipo, IdTicketUltimo, Cantidad FROM #F ORDER BY Serie;
    OPEN cFallas;
    FETCH NEXT FROM cFallas INTO @Serie, @IdEquipo, @IdTicket, @Cantidad;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @Entidad = CASE WHEN @IdEquipo IS NOT NULL THEN 'equipo' ELSE 'ticket' END;
        SET @IdEntidad = ISNULL(@IdEquipo, @IdTicket);
        SET @Titulo = CONCAT(N'El equipo ', @Serie, N' tiene ', @Cantidad, N' fallas en los últimos ', @Dias, N' días');
        SET @ClaveUnica = CONCAT(N'FALLAS:', @Serie);
        SET @Entrada = CONCAT(N'Umbral configurado: ', @Umbral, N' fallas en ', @Dias, N' días.');

        SET @Payload = (SELECT @Serie AS numeroSerie, @IdEquipo AS idEquipo, @Cantidad AS cantidad, @Dias AS periodoDias, @Umbral AS umbral,
                               JSON_QUERY((SELECT t.IdTicket AS idTicket, g.NumeroBoleta AS numeroBoleta,
                                                  CONVERT(CHAR(10), DATEADD(HOUR, -6, t.FechaRecepcion), 23) AS fecha,
                                                  t.TipoServicio AS tipoServicio, t.Estado AS estado, LEFT(te.Problema, 200) AS problema
                                           FROM Ticket t
                                           INNER JOIN TicketEquipo te ON te.IdTicket = t.IdTicket
                                           LEFT JOIN TicketGestion g ON g.IdTicket = t.IdTicket
                                           WHERE t.Activo = 1 AND t.Estado <> 'Cancelada'
                                             AND t.TipoServicio COLLATE Latin1_General_CI_AI IN (N'Reparacion', N'Garantia')
                                             AND t.FechaRecepcion >= @Desde AND UPPER(LTRIM(RTRIM(te.NumeroSerie))) = @Serie
                                           ORDER BY t.FechaRecepcion DESC FOR JSON PATH)) AS boletas
                        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

        EXEC sp_AiaSugerencia_Crear @Tipo = 'FallaRepetida', @Modulo = 'Tickets', @Entidad = @Entidad, @IdEntidad = @IdEntidad,
             @Titulo = @Titulo, @Origen = 'Regla', @IdRegla = @IdRegla, @Entrada = @Entrada,
             @Sugerencia = N'Revisar si conviene continuar el servicio, solicitar la baja del equipo o pedir una revisión especial.',
             @PayloadJson = @Payload, @ClaveUnica = @ClaveUnica, @IdSugerencia = @IdSugerencia OUTPUT, @Creada = @Creada OUTPUT;

        IF @Creada = 1
        BEGIN
            SET @Nuevos += 1;
            SET @ClaveNotif = CONCAT(N'AIA:', @IdSugerencia);
            DECLARE cAviso CURSOR LOCAL FAST_FORWARD FOR
                SELECT u.IdUsuario FROM Usuario u INNER JOIN Rol r ON r.IdRol = u.IdRol
                WHERE u.Activo = 1 AND r.Nombre COLLATE Latin1_General_CI_AI = @Responsable COLLATE Latin1_General_CI_AI;
            OPEN cAviso;
            FETCH NEXT FROM cAviso INTO @IdUsuarioAviso;
            WHILE @@FETCH_STATUS = 0
            BEGIN
                EXEC sp_Notificacion_Registrar @IdUsuario = @IdUsuarioAviso, @IdModulo = 2, @Titulo = @Titulo,
                     @Mensaje = N'El asistente detectó fallas repetidas. Revise el aviso para decidir cómo continuar.',
                     @Entidad = N'aviso-ia', @IdEntidad = @IdSugerencia, @EnviarCorreo = 0, @Tipo = 'AvisoIA',
                     @ClaveUnica = @ClaveNotif;
                FETCH NEXT FROM cAviso INTO @IdUsuarioAviso;
            END;
            CLOSE cAviso; DEALLOCATE cAviso;
        END;

        FETCH NEXT FROM cFallas INTO @Serie, @IdEquipo, @IdTicket, @Cantidad;
    END;
    CLOSE cFallas; DEALLOCATE cFallas;

    SELECT @Candidatos AS Candidatos, @Nuevos AS Nuevos, CAST(1 AS BIT) AS ReglaActiva;
END;
