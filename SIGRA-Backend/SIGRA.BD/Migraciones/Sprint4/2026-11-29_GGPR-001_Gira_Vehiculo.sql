IF OBJECT_ID(N'dbo.FK_Gira_Vehiculo', N'F') IS NULL
BEGIN
    ALTER TABLE [dbo].[Gira] WITH CHECK
        ADD CONSTRAINT [FK_Gira_Vehiculo]
        FOREIGN KEY ([IdVehiculo]) REFERENCES [dbo].[Vehiculo] ([IdVehiculo]);
END;

IF OBJECT_ID(N'dbo.FK_Gira_Coordinador', N'F') IS NULL
BEGIN
    ALTER TABLE [dbo].[Gira] WITH CHECK
        ADD CONSTRAINT [FK_Gira_Coordinador]
        FOREIGN KEY ([IdCoordinador]) REFERENCES [dbo].[Usuario] ([IdUsuario]);
END;
