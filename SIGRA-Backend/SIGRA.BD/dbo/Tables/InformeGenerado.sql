CREATE TABLE [dbo].[InformeGenerado] (
    [IdInforme]     INT             IDENTITY (1, 1) NOT NULL,
    [IdUsuario]     INT             NOT NULL,
    [Clave]         VARCHAR (40)    NOT NULL,
    [Titulo]        NVARCHAR (120)  NOT NULL,
    [Periodo]       NVARCHAR (80)   NOT NULL,
    [Formato]       VARCHAR (5)     NOT NULL,
    [NombreArchivo] NVARCHAR (120)  NOT NULL,
    [TipoContenido] VARCHAR (100)   NOT NULL,
    [Contenido]     VARBINARY (MAX) NOT NULL,
    [Fecha]         DATETIME2 (0)   CONSTRAINT [DF_InformeGenerado_Fecha] DEFAULT (sysutcdatetime()) NOT NULL,
    CONSTRAINT [PK_InformeGenerado] PRIMARY KEY CLUSTERED ([IdInforme] ASC),
    CONSTRAINT [FK_InformeGenerado_Usuario] FOREIGN KEY ([IdUsuario]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);


GO
CREATE NONCLUSTERED INDEX [IX_InformeGenerado_Usuario]
    ON [dbo].[InformeGenerado]([IdUsuario] ASC, [IdInforme] DESC);
