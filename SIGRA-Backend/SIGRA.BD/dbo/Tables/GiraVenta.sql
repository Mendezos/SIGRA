CREATE TABLE [dbo].[GiraVenta] (
    [IdGiraVenta] INT IDENTITY (1,1) NOT NULL,
    [IdGira] INT NOT NULL,
    [IdCliente] INT NOT NULL,
    [IdEquipo] INT NOT NULL,
    [Cantidad] INT NOT NULL,
    [Monto] DECIMAL (14,2) NOT NULL,
    [Estado] VARCHAR (40) NOT NULL,
    [IdUsuario] INT NOT NULL,
    [Fecha] DATETIME2 NOT NULL CONSTRAINT [DF_GiraVenta_Fecha] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_GiraVenta] PRIMARY KEY ([IdGiraVenta]),
    CONSTRAINT [FK_GiraVenta_Gira] FOREIGN KEY ([IdGira]) REFERENCES [dbo].[Gira] ([IdGira]),
    CONSTRAINT [FK_GiraVenta_Cliente] FOREIGN KEY ([IdCliente]) REFERENCES [dbo].[Cliente] ([IdCliente]),
    CONSTRAINT [FK_GiraVenta_Equipo] FOREIGN KEY ([IdEquipo]) REFERENCES [dbo].[Equipo] ([IdEquipo]),
    CONSTRAINT [FK_GiraVenta_Usuario] FOREIGN KEY ([IdUsuario]) REFERENCES [dbo].[Usuario] ([IdUsuario]),
    CONSTRAINT [CK_GiraVenta_Cantidad] CHECK ([Cantidad] > 0),
    CONSTRAINT [CK_GiraVenta_Monto] CHECK ([Monto] > 0),
    CONSTRAINT [CK_GiraVenta_Estado] CHECK ([Estado] IN ('Confirmada','Pendiente disponibilidad'))
);
