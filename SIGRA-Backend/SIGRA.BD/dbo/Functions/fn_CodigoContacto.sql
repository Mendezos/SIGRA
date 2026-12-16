-- Código propio de un registro de ContactoEmpresa (columna Codigo, generada por su secuencia). NULL si no existe.
CREATE FUNCTION dbo.fn_CodigoContacto (@Id INT)
RETURNS VARCHAR(20)
AS
BEGIN
    RETURN (SELECT Codigo FROM dbo.ContactoEmpresa WHERE IdContactoEmpresa = @Id);
END
