-- AIA-002 a 005, 007 y 009: lo que el agente propone (clasificación, técnico sugerido, borrador de resumen, casos similares) o avisa
-- (fallas repetidas, clientes con varias anomalías). El agente solo propone: aplicar el cambio lo hace una persona.
-- Estado: decisión de quien la recibe. Revision*: revisión posterior del administrador (AIA-009); las aprobadas forman el conjunto de ejemplos.
-- Origen: Regla (consulta o regla fija) o Modelo (respuesta del modelo de lenguaje).
-- PayloadJson guarda la propuesta original; ValorFinalJson lo que la persona aplicó realmente (si lo corrigió, quedan ambos).
CREATE TABLE [dbo].[AiaSugerencia] (
    [IdSugerencia] BIGINT IDENTITY (1, 1) NOT NULL,
    [Tipo] VARCHAR (30) NOT NULL,
    [Modulo] VARCHAR (30) NOT NULL,
    [IdRegla] INT NULL,
    [Origen] VARCHAR (10) CONSTRAINT [DF_AiaSugerencia_Origen] DEFAULT ('Regla') NOT NULL,
    [Entidad] VARCHAR (30) NOT NULL,
    [IdEntidad] INT NOT NULL,
    [Titulo] NVARCHAR (200) NOT NULL,
    [Entrada] NVARCHAR (MAX) NULL,
    [Sugerencia] NVARCHAR (MAX) NULL,
    [PayloadJson] NVARCHAR (MAX) NULL,
    [Confianza] DECIMAL (5, 2) NULL,
    [Estado] VARCHAR (12) CONSTRAINT [DF_AiaSugerencia_Estado] DEFAULT ('Pendiente') NOT NULL,
    [IdUsuarioDestino] INT NULL,
    [FechaCreacion] DATETIME2 CONSTRAINT [DF_AiaSugerencia_Fecha] DEFAULT (SYSUTCDATETIME()) NOT NULL,
    [FechaActualizacion] DATETIME2 NULL,
    [Decision] VARCHAR (30) NULL,
    [ValorFinalJson] NVARCHAR (MAX) NULL,
    [MotivoDecision] NVARCHAR (500) NULL,
    [IdUsuarioDecision] INT NULL,
    [FechaDecision] DATETIME2 NULL,
    [RevisionEstado] VARCHAR (12) CONSTRAINT [DF_AiaSugerencia_Revision] DEFAULT ('SinRevisar') NOT NULL,
    [RevisionCorreccion] NVARCHAR (MAX) NULL,
    [RevisionObservacion] NVARCHAR (500) NULL,
    [IdUsuarioRevision] INT NULL,
    [FechaRevision] DATETIME2 NULL,
    [ClaveUnica] NVARCHAR (150) NULL,
    CONSTRAINT [PK_AiaSugerencia] PRIMARY KEY CLUSTERED ([IdSugerencia] ASC),
    CONSTRAINT [CK_AiaSugerencia_Tipo] CHECK ([Tipo] IN ('CasoSimilar', 'Clasificacion', 'Asignacion', 'BorradorReporte', 'FallaRepetida', 'ClienteAnomalias')),
    CONSTRAINT [CK_AiaSugerencia_Origen] CHECK ([Origen] IN ('Regla', 'Modelo')),
    CONSTRAINT [CK_AiaSugerencia_Estado] CHECK ([Estado] IN ('Pendiente', 'Aceptada', 'Rechazada', 'Atendida', 'Expirada')),
    CONSTRAINT [CK_AiaSugerencia_Revision] CHECK ([RevisionEstado] IN ('SinRevisar', 'Aprobada', 'Rechazada')),
    CONSTRAINT [CK_AiaSugerencia_Confianza] CHECK ([Confianza] IS NULL OR ([Confianza] >= 0 AND [Confianza] <= 100)),
    CONSTRAINT [CK_AiaSugerencia_Payload] CHECK ([PayloadJson] IS NULL OR ISJSON([PayloadJson]) = 1),
    CONSTRAINT [CK_AiaSugerencia_ValorFinal] CHECK ([ValorFinalJson] IS NULL OR ISJSON([ValorFinalJson]) = 1),
    CONSTRAINT [CK_AiaSugerencia_MotivoRechazo] CHECK ([Estado] <> 'Rechazada' OR [MotivoDecision] IS NOT NULL),
    CONSTRAINT [CK_AiaSugerencia_RevisionRechazo] CHECK ([RevisionEstado] <> 'Rechazada' OR ([RevisionCorreccion] IS NOT NULL AND [RevisionObservacion] IS NOT NULL)),
    CONSTRAINT [FK_AiaSugerencia_Regla] FOREIGN KEY ([IdRegla]) REFERENCES [dbo].[AiaRegla] ([IdRegla]),
    CONSTRAINT [FK_AiaSugerencia_Destino] FOREIGN KEY ([IdUsuarioDestino]) REFERENCES [dbo].[Usuario] ([IdUsuario]),
    CONSTRAINT [FK_AiaSugerencia_Decision] FOREIGN KEY ([IdUsuarioDecision]) REFERENCES [dbo].[Usuario] ([IdUsuario]),
    CONSTRAINT [FK_AiaSugerencia_Revision] FOREIGN KEY ([IdUsuarioRevision]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);
GO
CREATE INDEX [IX_AiaSugerencia_Estado] ON [dbo].[AiaSugerencia] ([Estado], [Tipo], [FechaCreacion]);
GO
CREATE INDEX [IX_AiaSugerencia_Entidad] ON [dbo].[AiaSugerencia] ([Entidad], [IdEntidad]);
GO
CREATE INDEX [IX_AiaSugerencia_Destino] ON [dbo].[AiaSugerencia] ([IdUsuarioDestino], [Estado]);
GO
-- Una sola sugerencia o aviso activo (pendiente) por clave: así los procesos automáticos pueden repetirse sin duplicar.
CREATE UNIQUE INDEX [UX_AiaSugerencia_ClaveActiva] ON [dbo].[AiaSugerencia] ([ClaveUnica]) WHERE [ClaveUnica] IS NOT NULL AND [Estado] = 'Pendiente';
