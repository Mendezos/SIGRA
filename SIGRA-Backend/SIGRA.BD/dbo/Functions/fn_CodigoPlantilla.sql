-- Código propio de un registro de PlantillaContrato (columna Codigo, generada por su secuencia). NULL si no existe.
CREATE FUNCTION dbo.fn_CodigoPlantilla (@Id INT)
RETURNS VARCHAR(20)
AS
BEGIN
    RETURN (SELECT Codigo FROM dbo.PlantillaContrato WHERE IdPlantilla = @Id);
END
