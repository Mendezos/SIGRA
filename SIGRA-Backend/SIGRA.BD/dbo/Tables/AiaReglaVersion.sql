-- AIA-008: historial de versiones de cada regla. Cada vez que el administrador guarda, se agrega una fila con lo que quedó vigente.
CREATE TABLE [dbo].[AiaReglaVersion] (
    [IdVersion] INT IDENTITY (1, 1) NOT NULL,
    [IdRegla] INT NOT NULL,
    [Version] INT NOT NULL,
    [Condicion] NVARCHAR (500) NOT NULL,
    [Accion] NVARCHAR (200) NOT NULL,
    [ResponsableEscalamiento] NVARCHAR (100) NOT NULL,
    [ParametrosJson] NVARCHAR (MAX) NOT NULL,
    [Activa] BIT NOT NULL,
    [Observacion] NVARCHAR (300) NULL,
    [Fecha] DATETIME2 CONSTRAINT [DF_AiaReglaVersion_Fecha] DEFAULT (SYSUTCDATETIME()) NOT NULL,
    [IdUsuario] INT NULL,
    CONSTRAINT [PK_AiaReglaVersion] PRIMARY KEY CLUSTERED ([IdVersion] ASC),
    CONSTRAINT [UQ_AiaReglaVersion_Version] UNIQUE NONCLUSTERED ([IdRegla] ASC, [Version] ASC),
    CONSTRAINT [CK_AiaReglaVersion_Parametros] CHECK (ISJSON([ParametrosJson]) = 1),
    CONSTRAINT [FK_AiaReglaVersion_Regla] FOREIGN KEY ([IdRegla]) REFERENCES [dbo].[AiaRegla] ([IdRegla]),
    CONSTRAINT [FK_AiaReglaVersion_Usuario] FOREIGN KEY ([IdUsuario]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);
