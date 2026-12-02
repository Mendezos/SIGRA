IF COL_LENGTH('dbo.GiraCliente', 'IdTecnicoResponsable') IS NULL
    ALTER TABLE dbo.GiraCliente ADD IdTecnicoResponsable INT NULL;
GO

UPDATE parada
SET IdTecnicoResponsable = responsable.IdTecnicoAsignado
FROM dbo.GiraCliente parada
CROSS APPLY (
    SELECT TOP (1) gestion.IdTecnicoAsignado
    FROM dbo.TicketGestion gestion
    JOIN dbo.GiraTecnico tecnico
      ON tecnico.IdGira = parada.IdGira AND tecnico.IdUsuario = gestion.IdTecnicoAsignado
    WHERE gestion.IdTicket = parada.IdTicketExpress
       OR EXISTS (
          SELECT 1 FROM dbo.GiraClienteEquipo equipo
          WHERE equipo.IdGiraCliente = parada.IdGiraCliente AND equipo.IdTicket = gestion.IdTicket)
    ORDER BY gestion.NumeroBoleta, gestion.IdTicket
) responsable
WHERE parada.IdTecnicoResponsable IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_GiraCliente_TecnicoResponsable' AND parent_object_id = OBJECT_ID('dbo.GiraCliente'))
    ALTER TABLE dbo.GiraCliente WITH CHECK ADD CONSTRAINT FK_GiraCliente_TecnicoResponsable
        FOREIGN KEY (IdTecnicoResponsable) REFERENCES dbo.Usuario (IdUsuario);
