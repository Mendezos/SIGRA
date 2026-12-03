-- AIA-001: busca equipos del inventario por serie, marca o modelo y/o por estado (solo lectura). No devuelve costos ni fotos.
-- Hace falta al menos el texto o el estado para no listar todo el inventario. Tope de 50 filas; TotalCoincidencias trae el total.
CREATE PROCEDURE [dbo].[sp_AiaLectura_Equipo]
    @Texto NVARCHAR(100) = NULL, @Estado NVARCHAR(30) = NULL, @Maximo INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    SET @Maximo = CASE WHEN @Maximo IS NULL OR @Maximo < 1 THEN 20 WHEN @Maximo > 50 THEN 50 ELSE @Maximo END;
    SET @Texto = NULLIF(LTRIM(RTRIM(@Texto)), N'');
    SET @Estado = NULLIF(LTRIM(RTRIM(@Estado)), N'');
    IF @Texto IS NULL AND @Estado IS NULL THROW 50001, N'Indique una serie, marca, modelo o un estado para buscar equipos.', 1;
    IF @Estado IS NOT NULL AND @Estado NOT IN (N'Disponible', N'Alquilado', N'En mantenimiento', N'En reparación', N'En garantía', N'Dado de baja')
        THROW 50001, N'El estado del equipo no es válido.', 1;

    SELECT TOP (@Maximo) e.NumeroSerie, m.Marca, m.Modelo, e.Estado, e.Propietario, e.Ubicacion, e.Cantidad,
           CONVERT(VARCHAR(10), e.FechaBaja, 120) AS FechaBaja,
           COUNT(*) OVER () AS TotalCoincidencias
    FROM Equipo e
    INNER JOIN ModeloEquipo m ON m.IdModelo = e.IdModelo
    WHERE (@Estado IS NULL OR e.Estado = @Estado)
      AND (@Texto IS NULL OR CHARINDEX(@Texto, e.NumeroSerie) > 0 OR CHARINDEX(@Texto, m.Marca) > 0 OR CHARINDEX(@Texto, m.Modelo) > 0)
    ORDER BY e.NumeroSerie;
END;
