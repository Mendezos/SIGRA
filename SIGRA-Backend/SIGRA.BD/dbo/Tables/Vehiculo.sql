CREATE TABLE [dbo].[Vehiculo] (
    [IdVehiculo]  INT            IDENTITY (1, 1) NOT NULL,
    [Placa]       VARCHAR (20)   NOT NULL,
    [Descripcion] NVARCHAR (100) NULL,
    [Activo]      BIT            CONSTRAINT [DF_Vehiculo_Activo] DEFAULT (1) NOT NULL,
    CONSTRAINT [PK_Vehiculo] PRIMARY KEY ([IdVehiculo]),
    CONSTRAINT [UQ_Vehiculo_Placa] UNIQUE ([Placa])
);
