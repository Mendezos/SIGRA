-- Código corto de seguimiento (fácil de dictar). La columna la agrega Sincronizar-BD; aquí se crea su índice único.
IF COL_LENGTH('dbo.Ticket', 'CodigoCorto') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Ticket_CodigoCorto' AND object_id = OBJECT_ID('dbo.Ticket'))
    EXEC (N'CREATE UNIQUE NONCLUSTERED INDEX [UX_Ticket_CodigoCorto] ON [dbo].[Ticket]([CodigoCorto] ASC);');
GO
