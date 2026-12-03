CREATE TABLE [dbo].[GiraSitioInstalacion] (
    [IdGira] INT NOT NULL,
    [NombreSitio] NVARCHAR(150) NOT NULL,
    [Latitud] DECIMAL(9,6) NOT NULL,
    [Longitud] DECIMAL(9,6) NOT NULL,
    [PropiedadRadifax] BIT NOT NULL,
    [ReferenciaAnalisis] NVARCHAR(300) NULL,
    [ReferenciaPermiso] NVARCHAR(300) NULL,
    [IdGiraPrevia] INT NULL,
    [IdEquipoPrevio] INT NULL,
    CONSTRAINT [PK_GiraSitioInstalacion] PRIMARY KEY ([IdGira]),
    CONSTRAINT [FK_GiraSitioInstalacion_Gira] FOREIGN KEY ([IdGira]) REFERENCES [dbo].[Gira] ([IdGira]),
    CONSTRAINT [FK_GiraSitioInstalacion_GiraPrevia] FOREIGN KEY ([IdGiraPrevia]) REFERENCES [dbo].[Gira] ([IdGira]),
    CONSTRAINT [FK_GiraSitioInstalacion_EquipoPrevio] FOREIGN KEY ([IdEquipoPrevio]) REFERENCES [dbo].[Equipo] ([IdEquipo]),
    CONSTRAINT [CK_GiraSitioInstalacion_Coordenadas] CHECK ([Latitud] BETWEEN -90 AND 90 AND [Longitud] BETWEEN -180 AND 180),
    CONSTRAINT [CK_GiraSitioInstalacion_Analisis] CHECK (
        ([IdGiraPrevia] IS NULL AND [IdEquipoPrevio] IS NULL AND [ReferenciaAnalisis] IS NOT NULL AND LEN(TRIM([ReferenciaAnalisis])) > 0)
        OR ([IdGiraPrevia] IS NOT NULL AND [IdGiraPrevia] <> [IdGira] AND [IdEquipoPrevio] IS NULL AND [ReferenciaAnalisis] IS NULL)
        OR ([IdGiraPrevia] IS NULL AND [IdEquipoPrevio] IS NOT NULL AND [ReferenciaAnalisis] IS NULL)),
    CONSTRAINT [CK_GiraSitioInstalacion_Permiso] CHECK ([PropiedadRadifax] = 0 OR [ReferenciaPermiso] IS NULL)
);
GO
CREATE INDEX [IX_GiraSitioInstalacion_Coordenadas] ON [dbo].[GiraSitioInstalacion] ([Latitud], [Longitud]);
