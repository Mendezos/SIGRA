-- AIA-010 (y AIA-001 escenarios 2 y 5): historial y bitácora de todo lo que hace el agente, sea una consulta del chatbot, una alerta
-- automática, una sugerencia, un cambio de prioridad, una decisión de una persona o un intento sin permiso.
-- TipoAccion usa estos valores: Consulta, Reporte, Alerta, Sugerencia, Prioridad, Borrador, Decision, Configuracion, Revision, AccesoDenegado.
-- IdUsuario NULL significa que la acción la ejecutó el sistema (proceso automático). DatosJson guarda los datos que se usaron.
CREATE TABLE [dbo].[AiaAccion] (
    [IdAccion] BIGINT IDENTITY (1, 1) NOT NULL,
    [Fecha] DATETIME2 CONSTRAINT [DF_AiaAccion_Fecha] DEFAULT (SYSUTCDATETIME()) NOT NULL,
    [IdUsuario] INT NULL,
    [Modulo] VARCHAR (30) NULL,
    [Origen] VARCHAR (10) NOT NULL,
    [TipoAccion] VARCHAR (30) NOT NULL,
    [Entidad] VARCHAR (30) NULL,
    [IdEntidad] INT NULL,
    [IdRegla] INT NULL,
    [IdSugerencia] BIGINT NULL,
    [Pregunta] NVARCHAR (1000) NULL,
    [Respuesta] NVARCHAR (MAX) NULL,
    [Confianza] DECIMAL (5, 2) NULL,
    [Resultado] VARCHAR (20) CONSTRAINT [DF_AiaAccion_Resultado] DEFAULT ('Exitoso') NOT NULL,
    [Motivo] NVARCHAR (500) NULL,
    [RequiereAprobacion] BIT CONSTRAINT [DF_AiaAccion_Aprobacion] DEFAULT (0) NOT NULL,
    [IdUsuarioEscalamiento] INT NULL,
    [DatosJson] NVARCHAR (MAX) NULL,
    CONSTRAINT [PK_AiaAccion] PRIMARY KEY CLUSTERED ([IdAccion] ASC),
    CONSTRAINT [CK_AiaAccion_Origen] CHECK ([Origen] IN ('Regla', 'Modelo', 'Usuario')),
    CONSTRAINT [CK_AiaAccion_Resultado] CHECK ([Resultado] IN ('Exitoso', 'Denegado', 'SinDatos', 'Ambiguo', 'Pendiente', 'Error')),
    CONSTRAINT [CK_AiaAccion_Confianza] CHECK ([Confianza] IS NULL OR ([Confianza] >= 0 AND [Confianza] <= 100)),
    CONSTRAINT [CK_AiaAccion_Datos] CHECK ([DatosJson] IS NULL OR ISJSON([DatosJson]) = 1),
    CONSTRAINT [FK_AiaAccion_Usuario] FOREIGN KEY ([IdUsuario]) REFERENCES [dbo].[Usuario] ([IdUsuario]),
    CONSTRAINT [FK_AiaAccion_Regla] FOREIGN KEY ([IdRegla]) REFERENCES [dbo].[AiaRegla] ([IdRegla]),
    CONSTRAINT [FK_AiaAccion_Sugerencia] FOREIGN KEY ([IdSugerencia]) REFERENCES [dbo].[AiaSugerencia] ([IdSugerencia]),
    CONSTRAINT [FK_AiaAccion_Escalamiento] FOREIGN KEY ([IdUsuarioEscalamiento]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);
GO
CREATE INDEX [IX_AiaAccion_Fecha] ON [dbo].[AiaAccion] ([Fecha] DESC);
GO
CREATE INDEX [IX_AiaAccion_Usuario] ON [dbo].[AiaAccion] ([IdUsuario], [Fecha] DESC);
GO
CREATE INDEX [IX_AiaAccion_Entidad] ON [dbo].[AiaAccion] ([Entidad], [IdEntidad]);
