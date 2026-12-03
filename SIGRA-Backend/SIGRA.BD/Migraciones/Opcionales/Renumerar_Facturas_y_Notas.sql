-- OPCIONAL, NO se ejecuta con Sincronizar-BD. Cambia los números largos (FA-20261112093011123) al formato FA-AAAA-0001.
-- Revisarlo antes: cambia el número de documentos ya emitidos.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
;WITH n AS (
    SELECT f.IdFactura, f.NumeroFactura, YEAR(f.Fecha) AS Anio,
           ROW_NUMBER() OVER (PARTITION BY YEAR(f.Fecha) ORDER BY f.Fecha, f.IdFactura)
           + ISNULL((SELECT MAX(TRY_CONVERT(INT, SUBSTRING(x.NumeroFactura, 9, 10))) FROM dbo.Factura x
                     WHERE x.NumeroFactura LIKE CONCAT('FA-', YEAR(f.Fecha), '-%')), 0) AS Consecutivo
    FROM dbo.Factura f WHERE f.NumeroFactura NOT LIKE 'FA-[0-9][0-9][0-9][0-9]-%'
)
UPDATE n SET NumeroFactura = CONCAT('FA-', Anio, '-', FORMAT(Consecutivo, '0000'));
;WITH n AS (
    SELECT f.IdNotaCredito, f.NumeroNota, YEAR(f.Fecha) AS Anio,
           ROW_NUMBER() OVER (PARTITION BY YEAR(f.Fecha) ORDER BY f.Fecha, f.IdNotaCredito)
           + ISNULL((SELECT MAX(TRY_CONVERT(INT, SUBSTRING(x.NumeroNota, 9, 10))) FROM dbo.NotaCredito x
                     WHERE x.NumeroNota LIKE CONCAT('NC-', YEAR(f.Fecha), '-%')), 0) AS Consecutivo
    FROM dbo.NotaCredito f WHERE f.NumeroNota NOT LIKE 'NC-[0-9][0-9][0-9][0-9]-%'
)
UPDATE n SET NumeroNota = CONCAT('NC-', Anio, '-', FORMAT(Consecutivo, '0000'));
COMMIT;
