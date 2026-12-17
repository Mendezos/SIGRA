-- AIA-001 y AIA-004: técnicos activos y su disponibilidad en una fecha (solo lectura).
-- Disponible = no está en una gira (no cancelada) que cubra esa fecha. Entre los disponibles se prefiere al de menos boletas abiertas
-- (Asignada o En proceso). @Especialidad (Radios o Repetidoras) deja solo a quienes la tienen, como hace el módulo de boletas.
-- Orden: disponibles primero, luego menor carga, luego nombre.
CREATE PROCEDURE [dbo].[sp_AiaLectura_TecnicosDisponibles]
    @Fecha DATE, @Especialidad NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Fecha IS NULL THROW 50001, N'Falta la fecha para revisar la disponibilidad.', 1;
    SET @Especialidad = NULLIF(LTRIM(RTRIM(@Especialidad)), N'');
    IF @Especialidad IS NOT NULL AND @Especialidad NOT IN (N'Radios', N'Repetidoras')
        THROW 50001, N'La especialidad debe ser Radios o Repetidoras.', 1;

    SELECT u.IdUsuario AS IdTecnico, u.Nombre AS Tecnico,
           CAST(CASE WHEN gira.Nombre IS NULL THEN 1 ELSE 0 END AS BIT) AS Disponible,
           gira.Nombre AS EnGira,
           (SELECT COUNT(*) FROM TicketGestion g INNER JOIN Ticket t ON t.IdTicket = g.IdTicket
            WHERE g.IdTecnicoAsignado = u.IdUsuario AND t.Activo = 1 AND t.Estado IN (N'Asignada', N'En proceso')) AS BoletasAbiertas,
           (SELECT STRING_AGG(ue.Especialidad, N', ') FROM UsuarioEspecialidad ue WHERE ue.IdUsuario = u.IdUsuario) AS Especialidades
    FROM Usuario u
    INNER JOIN Rol r ON r.IdRol = u.IdRol
    OUTER APPLY (SELECT TOP 1 g.Nombre FROM GiraTecnico gt INNER JOIN Gira g ON g.IdGira = gt.IdGira
                 WHERE gt.IdUsuario = u.IdUsuario AND g.Estado <> N'Cancelada'
                   AND @Fecha BETWEEN CONVERT(DATE, g.FechaInicioCR) AND CONVERT(DATE, ISNULL(g.FechaFin, g.FechaInicioCR))
                 ORDER BY g.FechaInicioCR) gira
    WHERE u.Activo = 1 AND u.IdCliente IS NULL
      AND r.Nombre COLLATE Latin1_General_CI_AI = N'Tecnico'
      AND (@Especialidad IS NULL OR EXISTS (SELECT 1 FROM UsuarioEspecialidad ue WHERE ue.IdUsuario = u.IdUsuario AND ue.Especialidad = @Especialidad))
    ORDER BY CASE WHEN gira.Nombre IS NULL THEN 0 ELSE 1 END,
             (SELECT COUNT(*) FROM TicketGestion g INNER JOIN Ticket t ON t.IdTicket = g.IdTicket
              WHERE g.IdTecnicoAsignado = u.IdUsuario AND t.Activo = 1 AND t.Estado IN (N'Asignada', N'En proceso')),
             u.Nombre;
END;
