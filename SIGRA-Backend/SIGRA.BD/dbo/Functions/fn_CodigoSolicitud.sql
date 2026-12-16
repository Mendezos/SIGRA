-- Código propio de un registro de SolicitudFrecuencia (columna Codigo, generada por su secuencia). NULL si no existe.
CREATE FUNCTION dbo.fn_CodigoSolicitud (@Id INT)
RETURNS VARCHAR(20)
AS
BEGIN
    RETURN (SELECT Codigo FROM dbo.SolicitudFrecuencia WHERE IdSolicitud = @Id);
END
