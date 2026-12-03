-- AIA-001: detalle técnico de cada pregunta al asistente (consulta predefinida que se eligió, modelo usado, tokens y tiempo).
-- La parte visible para auditoría (usuario, pregunta, resultado) queda en AiaAccion; esta tabla sirve además para controlar el costo.
CREATE TABLE [dbo].[AiaConsulta] (
    [IdConsulta] BIGINT IDENTITY (1, 1) NOT NULL,
    [IdAccion] BIGINT NULL,
    [IdConversacion] UNIQUEIDENTIFIER NOT NULL,
    [IdUsuario] INT NOT NULL,
    [Fecha] DATETIME2 CONSTRAINT [DF_AiaConsulta_Fecha] DEFAULT (SYSUTCDATETIME()) NOT NULL,
    [CodigoConsulta] VARCHAR (60) NULL,
    [ParametrosJson] NVARCHAR (MAX) NULL,
    [Proveedor] VARCHAR (40) NULL,
    [Modelo] VARCHAR (80) NULL,
    [TokensEntrada] INT NULL,
    [TokensSalida] INT NULL,
    [DuracionMs] INT NULL,
    [Estado] VARCHAR (15) CONSTRAINT [DF_AiaConsulta_Estado] DEFAULT ('Ok') NOT NULL,
    [Error] NVARCHAR (500) NULL,
    CONSTRAINT [PK_AiaConsulta] PRIMARY KEY CLUSTERED ([IdConsulta] ASC),
    CONSTRAINT [CK_AiaConsulta_Estado] CHECK ([Estado] IN ('Ok', 'Denegada', 'Ambigua', 'SinDatos', 'Error')),
    CONSTRAINT [CK_AiaConsulta_Parametros] CHECK ([ParametrosJson] IS NULL OR ISJSON([ParametrosJson]) = 1),
    CONSTRAINT [FK_AiaConsulta_Accion] FOREIGN KEY ([IdAccion]) REFERENCES [dbo].[AiaAccion] ([IdAccion]),
    CONSTRAINT [FK_AiaConsulta_Usuario] FOREIGN KEY ([IdUsuario]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);
GO
CREATE INDEX [IX_AiaConsulta_Usuario] ON [dbo].[AiaConsulta] ([IdUsuario], [Fecha] DESC);
GO
CREATE INDEX [IX_AiaConsulta_Fecha] ON [dbo].[AiaConsulta] ([Fecha] DESC);
GO
CREATE INDEX [IX_AiaConsulta_Conversacion] ON [dbo].[AiaConsulta] ([IdConversacion]);
