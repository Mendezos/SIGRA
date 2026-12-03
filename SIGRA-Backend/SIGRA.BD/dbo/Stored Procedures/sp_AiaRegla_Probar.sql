-- AIA-008 "Probar": simula una regla con parámetros nuevos (o con los vigentes si @ParametrosJson es NULL) y dice cuántos casos habría
-- detectado, sin guardar ni cambiar nada. Aplica las mismas validaciones que Guardar. Devuelve dos conjuntos:
--  1) una fila: Codigo, Evaluados, Detectados, Descripcion;
--  2) la muestra: Elemento, Valor y ValorActual (cuánto da con los parámetros vigentes; solo en la prioridad).
-- Reglas: FALLAS_REPETIDAS_SERIE y CLIENTE_ANOMALIAS (sobre el historial de reportes), CLASIFICACION_TICKET y ASISTENTE_GENERAL
-- (sugerencias de los últimos 90 días con confianza menor al umbral) y PRIORIDAD_ALERTAS (alertas calculadas en los últimos 2 días).
CREATE PROCEDURE [dbo].[sp_AiaRegla_Probar]
    @Codigo VARCHAR(50), @ParametrosJson NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Vigente NVARCHAR(MAX), @Evaluados INT = 0, @Detectados INT = 0, @Descripcion NVARCHAR(300);
    DECLARE @Umbral DECIMAL(18, 4), @Dias INT, @Desde DATETIME2;
    DECLARE @PesoUrg INT, @PesoDia INT, @Tope INT, @UCrit INT, @UAlta INT, @UMedia INT;
    DECLARE @PesoUrgV INT, @PesoDiaV INT, @TopeV INT, @UCritV INT, @UAltaV INT, @UMediaV INT;

    SELECT @Vigente = ParametrosJson FROM AiaRegla WHERE Codigo = @Codigo;
    IF @Vigente IS NULL THROW 50001, N'La regla indicada no existe.', 1;
    IF @ParametrosJson IS NULL SET @ParametrosJson = @Vigente;
    EXEC sp_AiaRegla_ValidarParametros @ParametrosJson;

    CREATE TABLE #M (Elemento NVARCHAR(200) NOT NULL, Valor INT NOT NULL, ValorActual INT NULL, Orden INT IDENTITY(1, 1) NOT NULL);

    IF @Codigo = 'FALLAS_REPETIDAS_SERIE'
    BEGIN
        SET @Umbral = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.umbralFallas'));
        SET @Dias = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.periodoAnalisisDias'));
        IF @Umbral IS NULL OR @Dias IS NULL THROW 50001, N'Faltan los parámetros "umbralFallas" y "periodoAnalisisDias".', 1;
        SET @Desde = DATEADD(DAY, -@Dias, SYSUTCDATETIME());

        SELECT UPPER(LTRIM(RTRIM(te.NumeroSerie))) AS Serie, COUNT(DISTINCT t.IdTicket) AS Cantidad
        INTO #S
        FROM Ticket t INNER JOIN TicketEquipo te ON te.IdTicket = t.IdTicket
        WHERE t.Activo = 1 AND t.Estado <> 'Cancelada' AND t.TipoServicio COLLATE Latin1_General_CI_AI IN (N'Reparacion', N'Garantia')
          AND t.FechaRecepcion >= @Desde AND NULLIF(LTRIM(RTRIM(te.NumeroSerie)), N'') IS NOT NULL
        GROUP BY UPPER(LTRIM(RTRIM(te.NumeroSerie)));
        SELECT @Evaluados = COUNT(*), @Detectados = ISNULL(SUM(CASE WHEN Cantidad >= @Umbral THEN 1 ELSE 0 END), 0) FROM #S;
        INSERT #M (Elemento, Valor) SELECT TOP 10 CONCAT(N'Equipo ', Serie), Cantidad FROM #S WHERE Cantidad >= @Umbral ORDER BY Cantidad DESC, Serie;
        SET @Descripcion = CONCAT(N'Con ', @Umbral, N' fallas en ', @Dias, N' días se avisaría de ', @Detectados, N' de ', @Evaluados, N' equipos con reportes.');
    END
    ELSE IF @Codigo = 'CLIENTE_ANOMALIAS'
    BEGIN
        SET @Umbral = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.umbralTickets'));
        SET @Dias = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.periodoAnalisisDias'));
        IF @Umbral IS NULL OR @Dias IS NULL THROW 50001, N'Faltan los parámetros "umbralTickets" y "periodoAnalisisDias".', 1;
        SET @Desde = DATEADD(DAY, -@Dias, SYSUTCDATETIME());

        SELECT c.Empresa, COUNT(*) AS Cantidad
        INTO #K
        FROM Ticket t INNER JOIN Cliente c ON c.IdCliente = t.IdCliente
        WHERE t.Activo = 1 AND c.Activo = 1 AND t.Estado <> 'Cancelada' AND t.FechaRecepcion >= @Desde
        GROUP BY c.IdCliente, c.Empresa;
        SELECT @Evaluados = COUNT(*), @Detectados = ISNULL(SUM(CASE WHEN Cantidad >= @Umbral THEN 1 ELSE 0 END), 0) FROM #K;
        INSERT #M (Elemento, Valor) SELECT TOP 10 Empresa, Cantidad FROM #K WHERE Cantidad >= @Umbral ORDER BY Cantidad DESC, Empresa;
        SET @Descripcion = CONCAT(N'Con ', @Umbral, N' reportes en ', @Dias, N' días se avisaría de ', @Detectados, N' de ', @Evaluados, N' clientes con reportes.');
    END
    ELSE IF @Codigo IN ('CLASIFICACION_TICKET', 'ASISTENTE_GENERAL')
    BEGIN
        SET @Umbral = TRY_CONVERT(DECIMAL(18, 4), JSON_VALUE(@ParametrosJson, '$.umbralConfianza'));
        IF @Umbral IS NULL THROW 50001, N'Falta el parámetro "umbralConfianza".', 1;
        SET @Desde = DATEADD(DAY, -90, SYSUTCDATETIME());

        SELECT @Evaluados = COUNT(*), @Detectados = ISNULL(SUM(CASE WHEN Confianza < @Umbral THEN 1 ELSE 0 END), 0)
        FROM AiaSugerencia WHERE Confianza IS NOT NULL AND FechaCreacion >= @Desde;
        INSERT #M (Elemento, Valor) SELECT TOP 10 CONCAT(N'Sugerencia ', IdSugerencia, N' (', Tipo, N')'), CONVERT(INT, Confianza)
        FROM AiaSugerencia WHERE Confianza IS NOT NULL AND Confianza < @Umbral AND FechaCreacion >= @Desde ORDER BY Confianza, IdSugerencia;
        SET @Descripcion = CONCAT(N'Con confianza mínima de ', CONVERT(INT, @Umbral), N' quedarían para revisión ', @Detectados, N' de ', @Evaluados, N' sugerencias de los últimos 90 días.');
    END
    ELSE IF @Codigo = 'PRIORIDAD_ALERTAS'
    BEGIN
        SELECT @PesoUrg = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.pesoUrgencia')), @PesoDia = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.pesoDiaAtraso')),
               @Tope = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.topeDiasAtraso')), @UCrit = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.umbralCritica')),
               @UAlta = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.umbralAlta')), @UMedia = TRY_CONVERT(INT, JSON_VALUE(@ParametrosJson, '$.umbralMedia'));
        SELECT @PesoUrgV = TRY_CONVERT(INT, JSON_VALUE(@Vigente, '$.pesoUrgencia')), @PesoDiaV = TRY_CONVERT(INT, JSON_VALUE(@Vigente, '$.pesoDiaAtraso')),
               @TopeV = TRY_CONVERT(INT, JSON_VALUE(@Vigente, '$.topeDiasAtraso')), @UCritV = TRY_CONVERT(INT, JSON_VALUE(@Vigente, '$.umbralCritica')),
               @UAltaV = TRY_CONVERT(INT, JSON_VALUE(@Vigente, '$.umbralAlta')), @UMediaV = TRY_CONVERT(INT, JSON_VALUE(@Vigente, '$.umbralMedia'));
        IF @PesoUrg IS NULL OR @PesoDia IS NULL OR @Tope IS NULL OR @UCrit IS NULL OR @UAlta IS NULL OR @UMedia IS NULL
            THROW 50001, N'Faltan parámetros de prioridad (pesoUrgencia, pesoDiaAtraso, topeDiasAtraso, umbralCritica, umbralAlta, umbralMedia).', 1;

        SELECT p.ClaveAlerta, TRY_CONVERT(INT, JSON_VALUE(p.DetalleJson, '$.urgencia')) AS Urgencia, TRY_CONVERT(INT, JSON_VALUE(p.DetalleJson, '$.diasAtraso')) AS Dias
        INTO #P
        FROM AiaPuntaje p
        WHERE p.FechaCalculo >= DATEADD(DAY, -2, SYSUTCDATETIME()) AND p.DetalleJson IS NOT NULL;
        SELECT @Evaluados = COUNT(*) FROM #P;

        INSERT #M (Elemento, Valor, ValorActual)
        SELECT n.Nivel, ISNULL(nuevo.Cantidad, 0), ISNULL(actual.Cantidad, 0)
        FROM (VALUES ('Critica', 1), ('Alta', 2), ('Media', 3), ('Baja', 4)) n(Nivel, Orden)
        OUTER APPLY (SELECT COUNT(*) AS Cantidad FROM #P x CROSS APPLY dbo.fn_AiaPrioridad(x.Urgencia, x.Dias, @PesoUrg, @PesoDia, @Tope, @UCrit, @UAlta, @UMedia) f
                     WHERE f.Nivel = n.Nivel) nuevo
        OUTER APPLY (SELECT COUNT(*) AS Cantidad FROM #P x CROSS APPLY dbo.fn_AiaPrioridad(x.Urgencia, x.Dias, @PesoUrgV, @PesoDiaV, @TopeV, @UCritV, @UAltaV, @UMediaV) f
                     WHERE f.Nivel = n.Nivel) actual
        ORDER BY n.Orden;
        SELECT @Detectados = ISNULL(SUM(Valor), 0) FROM #M WHERE Elemento IN ('Critica', 'Alta');
        SET @Descripcion = CONCAT(N'Con estos valores, ', @Detectados, N' de las ', @Evaluados, N' alertas actuales quedarían como Crítica o Alta.');
    END
    ELSE
        THROW 50001, N'Esta regla todavía no se puede probar.', 1;

    SELECT @Codigo AS Codigo, @Evaluados AS Evaluados, @Detectados AS Detectados, @Descripcion AS Descripcion;
    SELECT Elemento, Valor, ValorActual FROM #M ORDER BY Orden;
END;
