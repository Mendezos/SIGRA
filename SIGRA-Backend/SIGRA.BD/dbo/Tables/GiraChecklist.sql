CREATE TABLE [dbo].[GiraChecklist] (
    [IdGira] INT NOT NULL,
    [Item] NVARCHAR(100) NOT NULL,
    [Obligatorio] BIT NOT NULL CONSTRAINT [DF_GiraChecklist_Obligatorio] DEFAULT (1),
    [Confirmado] BIT NOT NULL CONSTRAINT [DF_GiraChecklist_Confirmado] DEFAULT (0),
    [IdEquipo] INT NULL,
    [IdUsuarioConfirma] INT NULL,
    [FechaConfirmacion] DATETIME2 NULL,
    CONSTRAINT [PK_GiraChecklist] PRIMARY KEY ([IdGira], [Item]),
    CONSTRAINT [FK_GiraChecklist_Gira] FOREIGN KEY ([IdGira]) REFERENCES [dbo].[Gira] ([IdGira]),
    CONSTRAINT [FK_GiraChecklist_Equipo] FOREIGN KEY ([IdEquipo]) REFERENCES [dbo].[Equipo] ([IdEquipo]),
    CONSTRAINT [FK_GiraChecklist_Usuario] FOREIGN KEY ([IdUsuarioConfirma]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);
