-- AIA-006: prioridad calculada de cada alerta activa. La clave es la misma Clave que devuelve sp_Alertas_Unificadas, así que sirve
-- para alertas de cualquier módulo. Si se cambia la prioridad a mano, se conserva la calculada (Nivel) y el ajuste queda aparte (NivelManual).
-- Los factores y valores que influyeron en el puntaje van en DetalleJson (lo que muestra "Ver motivo").
CREATE TABLE [dbo].[AiaPuntaje] (
    [IdPuntaje] BIGINT IDENTITY (1, 1) NOT NULL,
    [ClaveAlerta] NVARCHAR (120) NOT NULL,
    [Puntaje] INT NOT NULL,
    [Nivel] VARCHAR (10) NOT NULL,
    [DetalleJson] NVARCHAR (MAX) NULL,
    [IdRegla] INT NULL,
    [FechaCalculo] DATETIME2 CONSTRAINT [DF_AiaPuntaje_Fecha] DEFAULT (SYSUTCDATETIME()) NOT NULL,
    [NivelManual] VARCHAR (10) NULL,
    [MotivoManual] NVARCHAR (300) NULL,
    [IdUsuarioManual] INT NULL,
    [FechaManual] DATETIME2 NULL,
    CONSTRAINT [PK_AiaPuntaje] PRIMARY KEY CLUSTERED ([IdPuntaje] ASC),
    CONSTRAINT [UQ_AiaPuntaje_Clave] UNIQUE NONCLUSTERED ([ClaveAlerta] ASC),
    CONSTRAINT [CK_AiaPuntaje_Nivel] CHECK ([Nivel] IN ('Critica', 'Alta', 'Media', 'Baja')),
    CONSTRAINT [CK_AiaPuntaje_NivelManual] CHECK ([NivelManual] IS NULL OR [NivelManual] IN ('Critica', 'Alta', 'Media', 'Baja')),
    CONSTRAINT [CK_AiaPuntaje_Puntaje] CHECK ([Puntaje] >= 0),
    CONSTRAINT [CK_AiaPuntaje_Detalle] CHECK ([DetalleJson] IS NULL OR ISJSON([DetalleJson]) = 1),
    CONSTRAINT [CK_AiaPuntaje_Manual] CHECK ([NivelManual] IS NULL OR ([MotivoManual] IS NOT NULL AND [IdUsuarioManual] IS NOT NULL)),
    CONSTRAINT [FK_AiaPuntaje_Regla] FOREIGN KEY ([IdRegla]) REFERENCES [dbo].[AiaRegla] ([IdRegla]),
    CONSTRAINT [FK_AiaPuntaje_UsuarioManual] FOREIGN KEY ([IdUsuarioManual]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);
GO
CREATE INDEX [IX_AiaPuntaje_Orden] ON [dbo].[AiaPuntaje] ([Puntaje] DESC, [FechaCalculo]);
