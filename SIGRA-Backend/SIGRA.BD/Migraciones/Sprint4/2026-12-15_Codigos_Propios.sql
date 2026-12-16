-- Código propio de cada registro (revisión final: "no mostrar las llaves primarias").
-- Cada tabla que se muestra con un código tiene la columna Codigo, generada por su propia secuencia
-- (independiente del identificador interno). Los registros existentes conservan el código que ya mostraban,
-- y la secuencia continúa desde el mayor código usado. Es idempotente.
SET NOCOUNT ON;

DECLARE @Tablas TABLE (Orden INT IDENTITY, Tabla SYSNAME, Llave SYSNAME, Prefijo VARCHAR(5), Digitos INT);
INSERT INTO @Tablas (Tabla, Llave, Prefijo, Digitos) VALUES
    ('Contrato',            'IdContrato',        'CT',  4),
    ('Gira',                'IdGira',            'GIR', 0),
    ('SolicitudFrecuencia', 'IdSolicitud',       'SF',  4),
    ('Cliente',             'IdCliente',         'CL',  4),
    ('Prospecto',           'IdProspecto',       'PR',  4),
    ('ContactoEmpresa',     'IdContactoEmpresa', 'CN',  4),
    ('Cotizacion',          'IdCotizacion',      'COT', 4),
    ('SeguimientoCRM',      'IdSeguimiento',     'SG',  4),
    ('SerieContactoCRM',    'IdSerie',           'SC',  4),
    ('RecordatorioBateria', 'IdRecordatorio',    'BT',  4),
    ('PlantillaContrato',   'IdPlantilla',       'PL',  3),
    ('InteraccionCRM',      'IdInteraccion',     'IN',  4),
    ('NotaCRM',             'IdNota',            'NT',  4);

DECLARE @i INT = 1, @n INT = (SELECT COUNT(*) FROM @Tablas);
DECLARE @Tabla SYSNAME, @Llave SYSNAME, @Prefijo VARCHAR(5), @Digitos INT, @Secuencia SYSNAME, @Sql NVARCHAR(MAX),
        @Formato NVARCHAR(400), @Siguiente BIGINT;

WHILE @i <= @n
BEGIN
    SELECT @Tabla = Tabla, @Llave = Llave, @Prefijo = Prefijo, @Digitos = Digitos FROM @Tablas WHERE Orden = @i;
    SET @Secuencia = N'seq_Codigo_' + @Tabla;

    -- Expresión que arma el código a partir de un número: CT-0001, GIR-12, PL-001...
    -- (NEXT VALUE FOR no se permite dentro de CASE, por eso el relleno con ceros usa FORMAT.)
    SET @Formato = N'''' + @Prefijo + N'-'' + ' + CASE WHEN @Digitos = 0 THEN N'CAST({n} AS VARCHAR(18))'
                   ELSE N'FORMAT({n}, ''' + REPLICATE('0', @Digitos) + N''')' END;

    IF COL_LENGTH(N'dbo.' + @Tabla, N'Codigo') IS NULL
    BEGIN
        SET @Sql = N'ALTER TABLE dbo.' + QUOTENAME(@Tabla) + N' ADD [Codigo] VARCHAR(20) NULL;';
        EXEC (@Sql);
    END;

    -- 1) Los registros sin código conservan el que ya se les mostraba.
    SET @Sql = N'UPDATE dbo.' + QUOTENAME(@Tabla) + N' SET [Codigo] = ' + REPLACE(@Formato, N'{n}', QUOTENAME(@Llave))
             + N' WHERE [Codigo] IS NULL;';
    EXEC (@Sql);

    -- 2) La secuencia propia arranca después del mayor número ya usado.
    SET @Sql = N'SELECT @s = ISNULL(MAX(TRY_CAST(SUBSTRING([Codigo], ' + CAST(LEN(@Prefijo) + 2 AS NVARCHAR(3)) + N', 18) AS BIGINT)), 0) + 1 FROM dbo.' + QUOTENAME(@Tabla) + N';';
    EXEC sp_executesql @Sql, N'@s BIGINT OUTPUT', @s = @Siguiente OUTPUT;

    IF OBJECT_ID(N'dbo.' + @Secuencia, N'SO') IS NULL
    BEGIN
        SET @Sql = N'CREATE SEQUENCE dbo.' + QUOTENAME(@Secuencia) + N' AS BIGINT START WITH ' + CAST(@Siguiente AS NVARCHAR(20)) + N' INCREMENT BY 1 NO CACHE;';
        EXEC (@Sql);
    END
    ELSE
    BEGIN
        -- Si alguien insertó códigos a mano por encima de la secuencia, se adelanta para no repetir.
        DECLARE @Actual BIGINT = (SELECT CAST(current_value AS BIGINT) FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.' + @Secuencia));
        IF @Actual < @Siguiente - 1
        BEGIN
            SET @Sql = N'ALTER SEQUENCE dbo.' + QUOTENAME(@Secuencia) + N' RESTART WITH ' + CAST(@Siguiente AS NVARCHAR(20)) + N';';
            EXEC (@Sql);
        END;
    END;

    -- 3) Los registros nuevos toman su código de la secuencia.
    IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_' + @Tabla + N'_Codigo')
    BEGIN
        SET @Sql = N'ALTER TABLE dbo.' + QUOTENAME(@Tabla) + N' ADD CONSTRAINT ' + QUOTENAME(N'DF_' + @Tabla + N'_Codigo')
                 + N' DEFAULT (' + REPLACE(@Formato, N'{n}', N'NEXT VALUE FOR dbo.' + QUOTENAME(@Secuencia)) + N') FOR [Codigo];';
        EXEC (@Sql);
    END;

    -- 4) Un código no se repite dentro de su tabla.
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_' + @Tabla + N'_Codigo' AND object_id = OBJECT_ID(N'dbo.' + @Tabla))
    BEGIN
        SET @Sql = N'CREATE UNIQUE NONCLUSTERED INDEX ' + QUOTENAME(N'UX_' + @Tabla + N'_Codigo') + N' ON dbo.' + QUOTENAME(@Tabla)
                 + N' ([Codigo]) WHERE [Codigo] IS NOT NULL;';
        EXEC (@Sql);
    END;

    SET @i += 1;
END;
