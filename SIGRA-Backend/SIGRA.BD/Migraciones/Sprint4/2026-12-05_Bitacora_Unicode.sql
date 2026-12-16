-- Bitácora: el detalle se guardaba en una columna VARCHAR (no Unicode), por lo que algunos caracteres se dañaban.
-- Se cambia a NVARCHAR y se reparan los textos que quedaron con la tilde "partida" (por ejemplo, Ã³ en lugar de ó).
-- Los caracteres que ya se habían convertido en "?" no se pueden recuperar. El script se puede ejecutar más de una vez.
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.Auditoria') AND name = 'Detalle' AND system_type_id IN (167, 175)) -- varchar, char
    EXEC (N'ALTER TABLE [dbo].[Auditoria] ALTER COLUMN [Detalle] NVARCHAR(MAX) NULL;');
GO

IF EXISTS (SELECT 1 FROM dbo.Auditoria WHERE Detalle LIKE N'%' + NCHAR(195) + N'%')
BEGIN
    UPDATE dbo.Auditoria
    SET Detalle = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(Detalle,
            NCHAR(195) + NCHAR(161), NCHAR(225)),   -- á
            NCHAR(195) + NCHAR(169), NCHAR(233)),   -- é
            NCHAR(195) + NCHAR(173), NCHAR(237)),   -- í
            NCHAR(195) + NCHAR(179), NCHAR(243)),   -- ó
            NCHAR(195) + NCHAR(186), NCHAR(250)),   -- ú
            NCHAR(195) + NCHAR(177), NCHAR(241))    -- ñ
    WHERE Detalle LIKE N'%' + NCHAR(195) + N'%';
END
GO
