IF OBJECT_ID(N'dbo.FK_GiraCliente_TicketExpress',N'F') IS NULL
BEGIN
    ALTER TABLE dbo.GiraCliente WITH CHECK ADD CONSTRAINT FK_GiraCliente_TicketExpress
        FOREIGN KEY (IdTicketExpress) REFERENCES dbo.Ticket(IdTicket);
END;
