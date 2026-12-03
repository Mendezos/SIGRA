CREATE VIEW [dbo].[vw_GiraInstalacionesPrevias]
AS
SELECT g.IdGira, CONVERT(INT, NULL) AS IdEquipo, g.Nombre AS NombreGira, s.NombreSitio,
       COALESCE(g.FechaRegresoReal, g.FechaInicio) AS FechaAntecedente,
       s.PropiedadRadifax, s.Latitud, s.Longitud
FROM dbo.GiraSitioInstalacion s
INNER JOIN dbo.Gira g ON g.IdGira = s.IdGira
WHERE g.Tipo = 'Instalacion' AND g.Estado = 'Cerrada'
UNION ALL
SELECT NULL, r.IdEquipo, NULL, CONVERT(NVARCHAR(150), TRIM(r.DireccionInstalacion)),
       CONVERT(DATETIME2, r.FechaRegistro), CONVERT(BIT, NULL), p.Latitud, p.Longitud
FROM dbo.RepetidoraDetalle r
CROSS APPLY (VALUES (CHARINDEX(',', r.CoordenadasGPS))) c(Separador)
CROSS APPLY (VALUES (
    TRY_CONVERT(DECIMAL(9,6), NULLIF(TRIM(LEFT(r.CoordenadasGPS, CASE WHEN c.Separador > 0 THEN c.Separador - 1 ELSE 0 END)), '')),
    TRY_CONVERT(DECIMAL(9,6), NULLIF(TRIM(SUBSTRING(r.CoordenadasGPS, c.Separador + 1, 50)), ''))
)) p(Latitud, Longitud)
WHERE c.Separador > 0 AND p.Latitud BETWEEN -90 AND 90 AND p.Longitud BETWEEN -180 AND 180
  AND NULLIF(TRIM(r.DireccionInstalacion), '') IS NOT NULL;
