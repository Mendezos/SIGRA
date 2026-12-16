-- Código propio de un registro de Prospecto (columna Codigo, generada por su secuencia). NULL si no existe.
CREATE FUNCTION dbo.fn_CodigoProspecto (@Id INT)
RETURNS VARCHAR(20)
AS
BEGIN
    RETURN (SELECT Codigo FROM dbo.Prospecto WHERE IdProspecto = @Id);
END
