-- Código propio de un registro de Gira (columna Codigo, generada por su secuencia). NULL si no existe.
CREATE FUNCTION dbo.fn_CodigoGira (@Id INT)
RETURNS VARCHAR(20)
AS
BEGIN
    RETURN (SELECT Codigo FROM dbo.Gira WHERE IdGira = @Id);
END
