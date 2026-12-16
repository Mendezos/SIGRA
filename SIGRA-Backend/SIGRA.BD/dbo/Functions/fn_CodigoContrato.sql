-- Código propio de un registro de Contrato (columna Codigo, generada por su secuencia). NULL si no existe.
CREATE FUNCTION dbo.fn_CodigoContrato (@Id INT)
RETURNS VARCHAR(20)
AS
BEGIN
    RETURN (SELECT Codigo FROM dbo.Contrato WHERE IdContrato = @Id);
END
