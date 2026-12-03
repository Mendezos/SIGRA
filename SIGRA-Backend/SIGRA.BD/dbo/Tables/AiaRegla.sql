-- AIA-008: reglas del agente de IA (umbrales, períodos, escalamiento). La configuración vigente vive aquí; cada cambio crea una
-- versión nueva en AiaReglaVersion. Los valores numéricos van en ParametrosJson (por ejemplo umbralConfianza, periodoAnalisisDias).
CREATE TABLE [dbo].[AiaRegla] (
    [IdRegla] INT IDENTITY (1, 1) NOT NULL,
    [Codigo] VARCHAR (50) NOT NULL,
    [IdHistoria] VARCHAR (10) NULL,
    [Nombre] NVARCHAR (150) NOT NULL,
    [Descripcion] NVARCHAR (500) NULL,
    [Condicion] NVARCHAR (500) NOT NULL,
    [Accion] NVARCHAR (200) NOT NULL,
    [ResponsableEscalamiento] NVARCHAR (100) NOT NULL,
    [ParametrosJson] NVARCHAR (MAX) CONSTRAINT [DF_AiaRegla_Parametros] DEFAULT (N'{}') NOT NULL,
    [Activa] BIT CONSTRAINT [DF_AiaRegla_Activa] DEFAULT (1) NOT NULL,
    [Version] INT CONSTRAINT [DF_AiaRegla_Version] DEFAULT (1) NOT NULL,
    [FechaModificacion] DATETIME2 CONSTRAINT [DF_AiaRegla_Fecha] DEFAULT (SYSUTCDATETIME()) NOT NULL,
    [IdUsuarioModifico] INT NULL,
    CONSTRAINT [PK_AiaRegla] PRIMARY KEY CLUSTERED ([IdRegla] ASC),
    CONSTRAINT [UQ_AiaRegla_Codigo] UNIQUE NONCLUSTERED ([Codigo] ASC),
    CONSTRAINT [CK_AiaRegla_Parametros] CHECK (ISJSON([ParametrosJson]) = 1),
    CONSTRAINT [FK_AiaRegla_Usuario] FOREIGN KEY ([IdUsuarioModifico]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);
