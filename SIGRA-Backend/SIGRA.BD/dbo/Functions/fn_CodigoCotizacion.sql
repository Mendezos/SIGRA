-- Código propio de un registro de Cotizacion (columna Codigo, generada por su secuencia). NULL si no existe.
CREATE FUNCTION dbo.fn_CodigoCotizacion (@Id INT)
RETURNS VARCHAR(20)
AS
BEGIN
    RETURN (SELECT Codigo FROM dbo.Cotizacion WHERE IdCotizacion = @Id);
END
