CREATE TABLE [dbo].[GiraResumenEjecutivo] (
    [IdGira] INT NOT NULL,
    [Estado] VARCHAR (20) NOT NULL,
    [Texto] NVARCHAR (MAX) NULL,
    [Detalle] NVARCHAR (MAX) NULL,
    [CantidadBoletas] INT NOT NULL,
    [FechaGeneracion] DATETIME2 NOT NULL CONSTRAINT [DF_GiraResumenEjecutivo_Fecha] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_GiraResumenEjecutivo] PRIMARY KEY ([IdGira]),
    CONSTRAINT [FK_GiraResumenEjecutivo_Gira] FOREIGN KEY ([IdGira]) REFERENCES [dbo].[Gira] ([IdGira]),
    CONSTRAINT [CK_GiraResumenEjecutivo_Estado] CHECK ([Estado] IN ('Generado', 'SinDatos', 'NoDisponible')),
    CONSTRAINT [CK_GiraResumenEjecutivo_Contenido] CHECK (
        ([Estado] = 'Generado' AND [Texto] IS NOT NULL AND [Detalle] IS NOT NULL AND [CantidadBoletas] > 0)
        OR ([Estado] = 'SinDatos' AND [Texto] IS NULL AND [Detalle] IS NULL AND [CantidadBoletas] = 0)
        OR ([Estado] = 'NoDisponible' AND [Texto] IS NULL AND [Detalle] IS NOT NULL AND [CantidadBoletas] > 0)
    )
);
