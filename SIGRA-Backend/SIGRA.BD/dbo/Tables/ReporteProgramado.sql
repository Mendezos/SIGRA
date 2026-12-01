CREATE TABLE [dbo].[ReporteProgramado] (
    [IdUsuario]   INT           NOT NULL,
    [Formato]     VARCHAR (5)   NOT NULL,
    [DiaSemana]   TINYINT       NOT NULL,
    [Correo]      VARCHAR (150) NOT NULL,
    [UltimoEnvio] DATE          NULL,
    CONSTRAINT [PK_ReporteProgramado] PRIMARY KEY CLUSTERED ([IdUsuario] ASC),
    CONSTRAINT [CK_ReporteProgramado_Dia] CHECK ([DiaSemana] BETWEEN 1 AND 7),
    CONSTRAINT [FK_ReporteProgramado_Usuario] FOREIGN KEY ([IdUsuario]) REFERENCES [dbo].[Usuario] ([IdUsuario])
);
