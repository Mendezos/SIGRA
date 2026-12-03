CREATE TABLE [dbo].[ConfiguracionGiras] (
    [Id] INT NOT NULL,
    [MinutosJornada] INT NOT NULL CONSTRAINT [DF_ConfiguracionGiras_Minutos] DEFAULT (480),
    CONSTRAINT [PK_ConfiguracionGiras] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ConfiguracionGiras_Id] CHECK ([Id]=1),
    CONSTRAINT [CK_ConfiguracionGiras_Minutos] CHECK ([MinutosJornada] BETWEEN 1 AND 1440)
);
