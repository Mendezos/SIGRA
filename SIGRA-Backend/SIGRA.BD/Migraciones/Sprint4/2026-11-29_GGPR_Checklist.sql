INSERT INTO dbo.GiraChecklist (IdGira, Item)
SELECT g.IdGira, items.Item
FROM dbo.Gira g
CROSS JOIN (VALUES (N'Repetidora'), (N'Duplexor'), (N'Cable'),
    (N'Antena'), (N'Conectores'), (N'Batería'), (N'Herramientas')) AS items(Item)
WHERE g.Tipo='Instalacion' AND g.Estado='Planificada'
  AND NOT EXISTS (SELECT 1 FROM dbo.GiraChecklist c WHERE c.IdGira=g.IdGira AND c.Item=items.Item);
