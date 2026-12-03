CREATE PROCEDURE [dbo].[sp_Ticket_Listar] @Filtro NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Texto NVARCHAR(200) = JSON_VALUE(@Filtro, '$.texto'),
        @Cliente INT = TRY_CONVERT(INT, JSON_VALUE(@Filtro, '$.idCliente')),
        @Tecnico INT = TRY_CONVERT(INT, JSON_VALUE(@Filtro, '$.idTecnico')),
        @Tipo NVARCHAR(50) = JSON_VALUE(@Filtro, '$.tipoServicio'),
        @Estado NVARCHAR(30) = JSON_VALUE(@Filtro, '$.estado'),
        @Resolucion NVARCHAR(50) = JSON_VALUE(@Filtro, '$.resolucion'),
        @Desde DATE = TRY_CONVERT(DATE, JSON_VALUE(@Filtro, '$.desde')),
        @Hasta DATE = TRY_CONVERT(DATE, JSON_VALUE(@Filtro, '$.hasta')),
        @Inactivos BIT = CASE WHEN JSON_VALUE(@Filtro, '$.incluirInactivos') = 'true' THEN 1 ELSE 0 END,
        @SinRecepcion BIT = CASE WHEN JSON_VALUE(@Filtro, '$.sinRecepcionFisica') = 'true' THEN 1 ELSE 0 END,
        @Disponibles BIT = CASE WHEN JSON_VALUE(@Filtro, '$.disponibles') = 'true' THEN 1 ELSE 0 END,
        @ParaTecnico INT = TRY_CONVERT(INT, JSON_VALUE(@Filtro, '$.paraTecnico')),
        @Grupo NVARCHAR(30) = JSON_VALUE(@Filtro, '$.grupo'),
        @Pagina INT = COALESCE(TRY_CONVERT(INT, JSON_VALUE(@Filtro, '$.pagina')), 1),
        @Tamano INT = COALESCE(TRY_CONVERT(INT, JSON_VALUE(@Filtro, '$.tamanoPagina')), 10);
    IF @Pagina < 1 OR @Tamano < 1 OR @Tamano > 100 THROW 50001, 'La paginación indicada no es válida.', 1;
    SELECT v.IdTicket INTO #Coincidencias FROM vw_TicketDetalle v
    WHERE (@Inactivos = 1 OR v.Activo = 1)
      AND (@Cliente IS NULL OR v.IdCliente = @Cliente)
      AND (@Tecnico IS NULL OR v.IdTecnicoAsignado = @Tecnico)
      AND (NULLIF(@Tipo, '') IS NULL OR v.TipoServicio = @Tipo)
      AND (NULLIF(@Estado, '') IS NULL OR v.Estado = @Estado)
      AND (NULLIF(@Resolucion, '') IS NULL OR JSON_VALUE(v.TrabajoJson, '$.resolucion') = @Resolucion)
      AND (@Desde IS NULL OR CONVERT(DATE, SWITCHOFFSET(v.FechaRecepcion, '-06:00')) >= @Desde)
      AND (@Hasta IS NULL OR CONVERT(DATE, SWITCHOFFSET(v.FechaRecepcion, '-06:00')) <= @Hasta)
      -- Grupos que usa el dashboard: abiertas, mantenimiento, reparacion, espera (de repuesto) y sinTecnico.
      AND (NULLIF(@Grupo, '') IS NULL OR (v.Estado IN ('Creada', 'Asignada', 'En proceso') AND (
               @Grupo = 'abiertas'
            OR (@Grupo = 'sinTecnico' AND v.IdTecnicoAsignado IS NULL)
            OR (@Grupo = 'espera' AND EXISTS (SELECT 1 FROM TicketEsperaRepuesto e WHERE e.IdTicket = v.IdTicket AND e.Fin IS NULL))
            OR (@Grupo = 'mantenimiento' AND v.TipoServicio LIKE 'Mantenimiento%' AND NOT EXISTS (SELECT 1 FROM TicketEsperaRepuesto e WHERE e.IdTicket = v.IdTicket AND e.Fin IS NULL))
            OR (@Grupo = 'reparacion' AND v.TipoServicio = N'Reparación' AND NOT EXISTS (SELECT 1 FROM TicketEsperaRepuesto e WHERE e.IdTicket = v.IdTicket AND e.Fin IS NULL)))))
      AND (@SinRecepcion = 0 OR (v.FechaRecepcionFisica IS NULL AND v.Estado IN ('Creada', 'Asignada')))
      -- Boletas disponibles: nadie las ha tomado; para un técnico, solo las de equipos de sus especialidades.
      AND (@Disponibles = 0 OR (v.IdTecnicoAsignado IS NULL AND v.Estado IN ('Creada', 'En proceso')))
      AND (@ParaTecnico IS NULL OR NOT EXISTS (SELECT 1 FROM TicketEquipo te WHERE te.IdTicket = v.IdTicket
              AND NOT EXISTS (SELECT 1 FROM UsuarioEspecialidad ue WHERE ue.IdUsuario = @ParaTecnico AND ue.Especialidad = te.Especialidad)))
      AND (NULLIF(@Texto, '') IS NULL OR v.Empresa LIKE '%' + @Texto + '%'
           OR v.Contacto LIKE '%' + @Texto + '%' OR CONVERT(VARCHAR(20), v.NumeroBoleta) LIKE '%' + @Texto + '%'
           OR v.CodigoSeguimiento LIKE '%' + @Texto + '%'
           OR REPLACE(v.CodigoCorto, '-', '') LIKE '%' + NULLIF(REPLACE(@Texto, '-', ''), '') + '%'
           OR EXISTS (SELECT 1 FROM TicketEquipo te WHERE te.IdTicket = v.IdTicket AND te.NumeroSerie LIKE '%' + @Texto + '%'));
    SELECT v.* FROM vw_TicketDetalle v INNER JOIN #Coincidencias c ON c.IdTicket = v.IdTicket
    ORDER BY v.NumeroBoleta DESC OFFSET ((@Pagina - 1) * @Tamano) ROWS FETCH NEXT @Tamano ROWS ONLY;
    SELECT COUNT(*) FROM #Coincidencias;
END;
