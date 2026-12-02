CREATE TABLE [dbo].[GiraClienteEquipo] (
    [IdGiraCliente] INT NOT NULL,
    [IdEquipo] INT NOT NULL,
    [Origen] VARCHAR(20) NOT NULL,
    [IdTicket] INT NULL,
    [IdTicketExistente] INT NULL,
    CONSTRAINT [PK_GiraClienteEquipo] PRIMARY KEY ([IdGiraCliente], [IdEquipo]),
    CONSTRAINT [FK_GiraClienteEquipo_Cliente] FOREIGN KEY ([IdGiraCliente]) REFERENCES [dbo].[GiraCliente] ([IdGiraCliente]),
    CONSTRAINT [FK_GiraClienteEquipo_Equipo] FOREIGN KEY ([IdEquipo]) REFERENCES [dbo].[Equipo] ([IdEquipo]),
    CONSTRAINT [FK_GiraClienteEquipo_Ticket] FOREIGN KEY ([IdTicket]) REFERENCES [dbo].[Ticket] ([IdTicket]),
    CONSTRAINT [FK_GiraClienteEquipo_TicketExistente] FOREIGN KEY ([IdTicketExistente]) REFERENCES [dbo].[Ticket] ([IdTicket]),
    CONSTRAINT [CK_GiraClienteEquipo_Origen] CHECK ([Origen] IN ('Contrato', 'Manual'))
);
