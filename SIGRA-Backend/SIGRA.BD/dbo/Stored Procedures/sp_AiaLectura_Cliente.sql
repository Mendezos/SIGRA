-- AIA-001: resumen de clientes por nombre de empresa (solo lectura): sector, flota, vendedor y cantidad de boletas. No devuelve contacto,
-- teléfono, correo ni dirección. @IdVendedorAlcance: cuando viene, solo se ven los clientes de ese vendedor.
CREATE PROCEDURE [dbo].[sp_AiaLectura_Cliente]
    @Texto NVARCHAR(100), @IdVendedorAlcance INT = NULL, @Maximo INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET @Maximo = CASE WHEN @Maximo IS NULL OR @Maximo < 1 THEN 10 WHEN @Maximo > 30 THEN 30 ELSE @Maximo END;
    SET @Texto = NULLIF(LTRIM(RTRIM(@Texto)), N'');
    IF @Texto IS NULL THROW 50001, N'Indique el nombre de la empresa a buscar.', 1;

    SELECT TOP (@Maximo) c.Empresa, c.Sector, c.TamanoFlota, vend.Nombre AS Vendedor, c.Activo,
           (SELECT COUNT(*) FROM Ticket t WHERE t.IdCliente = c.IdCliente AND t.Activo = 1 AND t.Estado <> N'Cancelada') AS BoletasTotales,
           (SELECT COUNT(*) FROM Ticket t WHERE t.IdCliente = c.IdCliente AND t.Activo = 1 AND t.Estado IN (N'Creada', N'Asignada', N'En proceso')) AS BoletasAbiertas,
           (SELECT COUNT(*) FROM Ticket t WHERE t.IdCliente = c.IdCliente AND t.Activo = 1 AND t.Estado <> N'Cancelada'
                  AND t.FechaRecepcion >= DATEADD(DAY, -30, SYSUTCDATETIME())) AS BoletasUltimos30Dias,
           COUNT(*) OVER () AS TotalCoincidencias
    FROM Cliente c
    LEFT JOIN Usuario vend ON vend.IdUsuario = c.IdVendedor
    WHERE CHARINDEX(@Texto, c.Empresa) > 0
      AND (@IdVendedorAlcance IS NULL OR c.IdVendedor = @IdVendedorAlcance)
    ORDER BY c.Empresa;
END;
