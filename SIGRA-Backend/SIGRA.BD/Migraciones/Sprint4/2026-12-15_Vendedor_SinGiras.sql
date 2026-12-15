-- Cierre del Sprint 4 (revisión de la profesora, punto 14): el vendedor no participa en las giras técnicas,
-- así que su rol deja de tener acceso al módulo de Giras (módulo 8). Idempotente.
DELETE rp
FROM dbo.RolPermiso rp
INNER JOIN dbo.Rol r ON r.IdRol = rp.IdRol
INNER JOIN dbo.Permiso p ON p.IdPermiso = rp.IdPermiso
WHERE r.Nombre COLLATE Latin1_General_CI_AI = N'Vendedor / Ejecutivo de cuenta'
  AND p.IdModulo = 8;
