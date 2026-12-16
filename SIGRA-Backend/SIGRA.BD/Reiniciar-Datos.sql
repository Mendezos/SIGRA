/*
Reiniciar-Datos.sql

Borra la INFORMACIÓN de las tablas (boletas, contratos, giras, clientes, inventario de equipos, bitácoras, sesiones, etc.)
sin borrar la base de datos ni su estructura, y deja las cuentas de usuario de prueba.

SE CONSERVAN: Rol, Modulo, Permiso, RolPermiso, PoliticaSeguridad, configuraciones, reglas de la IA, catálogos de equipos
(categorías, modelos, proveedores, stock mínimo) y requisitos de instalación.
SE VACÍAN Y SE VUELVEN A CARGAR: los accesorios y repuestos de cada modelo (AccesorioModelo y Repuesto). Los contratos y las boletas
descuentan de su stock, así que, si se conservaran, cada reinicio dejaría menos existencias (hasta que activar un contrato falle por falta de stock).
Script.PostDeployment.sql los crea de nuevo con las cantidades iniciales.
USUARIOS: no se borran a ciegas. Las cuentas de la lista de abajo se crean o se actualizan (rol, nombre, contraseña,
datos personales, desbloqueo) y las demás cuentas se eliminan. Lo que en tablas conservadas apuntaba a una cuenta
eliminada pasa a la cuenta admin@radifaxcr.com o a NULL.

Todo corre en una sola transacción: si algo falla, no queda nada a medias.
Se ejecuta con Reiniciar-Datos.cjs (pide confirmación). No lo ejecute a mano sobre una base con datos reales.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Conservar TABLE (Nombre SYSNAME PRIMARY KEY);
INSERT @Conservar (Nombre) VALUES
    (N'Rol'), (N'Modulo'), (N'Permiso'), (N'RolPermiso'), (N'PoliticaSeguridad'), (N'ConfiguracionGiras'), (N'ConfiguracionTickets'),
    (N'AiaRegla'), (N'AiaReglaVersion'), (N'RequisitoInstalacion'), (N'CategoriaEquipo'), (N'ModeloEquipo'),
    (N'Proveedor'), (N'StockMinimoCategoria'), (N'Usuario');

CREATE TABLE #U (
    Correo VARCHAR(150) PRIMARY KEY, Nombre NVARCHAR(150), Rol NVARCHAR(100), Hash VARCHAR(255), Activo BIT,
    Cedula VARCHAR(20), Nacimiento DATE, Telefono VARCHAR(20), Direccion NVARCHAR(300), EstadoCivil NVARCHAR(50),
    Grado NVARCHAR(100), Salario DECIMAL(18,2)
);
INSERT #U (Correo, Nombre, Rol, Hash, Activo, Cedula, Nacimiento, Telefono, Direccion, EstadoCivil, Grado, Salario) VALUES
    (N'admin@radifaxcr.com', N'Administrador Radifax', N'Administrador del sistema', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '101110111', '1985-03-12', '88001001', N'San José, Escazú', N'Soltero/a', N'Licenciatura', 1500000),
    (N'adriana.mora@radifaxcr.com', N'Adriana Mora Quirós', N'Administrador del sistema', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '112220222', '1980-07-21', '88001002', N'Heredia, Barva', N'Casado/a', N'Maestría', 2100000),
    (N'jorge.montero@radifaxcr.com', N'Jorge Luis Montero', N'Gerente', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '113330333', '1978-04-09', '88001003', N'San José, Santa Ana', N'Casado/a', N'Licenciatura', 2300000),
    (N'maria.ceciliano@radifaxcr.com', N'María Fernanda Ceciliano', N'Recepcionista', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '303330333', '1992-11-05', '88001004', N'Cartago, Paraíso', N'Soltero/a', N'Bachillerato universitario', 750000),
    (N'ricardo.infante@radifaxcr.com', N'Ricardo Infante', N'Técnico', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '204440444', '1990-02-17', '88001005', N'Alajuela, Grecia', N'Casado/a', N'Técnico', 950000),
    (N'ignacio.lopez@radifaxcr.com', N'Ignacio López', N'Técnico', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '405550555', '1995-09-30', '88001006', N'San José, Desamparados', N'Soltero/a', N'Diplomado', 900000),
    (N'kimberly.sanchez@radifaxcr.com', N'Kimberly Sánchez', N'Vendedor / Ejecutivo de cuenta', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '506660666', '1993-06-14', '88001007', N'Heredia, Santo Domingo', N'Unión libre', N'Licenciatura', 1100000),
    (N'alejandro.arias@radifaxcr.com', N'Alejandro Arias', N'Vendedor / Ejecutivo de cuenta', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '607770777', '1991-01-23', '88001008', N'San José, Moravia', N'Soltero/a', N'Bachillerato universitario', 1050000),
    (N'henry.ortiz@radifaxcr.com', N'Henry Ortiz', N'Vendedor / Ejecutivo de cuenta', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '708880888', '1988-12-01', '88001009', N'Puntarenas, Esparza', N'Divorciado/a', N'Bachillerato universitario', 1050000),
    (N'andres.vargas@radifaxcr.com', N'Andrés Vargas Solano', N'Coordinador técnico', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 1, '809990999', '1989-05-18', '88001010', N'San José, Curridabat', N'Soltero/a', N'Licenciatura', 1300000),
    (N'paula.rojas@radifaxcr.com', N'Paula Rojas Chaves', N'Vendedor / Ejecutivo de cuenta', '$2a$12$Qd.xIS2To6BTDoA1QHqJ9uO0fr3J2o0wxVY3RqyuN2wlfZdGggG7O', 0, '910001000', '1987-10-02', '88001011', N'Limón, Guápiles', N'Soltero/a', N'Diplomado', 900000);

DECLARE @s SYSNAME, @t SYSNAME, @sql NVARCHAR(MAX), @n INT, @IdAdmin INT;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 0) Los roles base tienen que existir (los crea Sincronizar-BD.cjs)
    IF EXISTS (
        SELECT 1 FROM (VALUES (N'Administrador del sistema'), (N'Gerente'), (N'Coordinador técnico'), (N'Técnico'),
                              (N'Vendedor / Ejecutivo de cuenta'), (N'Recepcionista')) v (n)
        WHERE NOT EXISTS (SELECT 1 FROM Rol r WHERE r.Nombre COLLATE Latin1_General_CI_AI = v.n))
        THROW 50001, 'Faltan roles base. Ejecute primero Sincronizar-BD.cjs.', 1;

    -- 1) Se desactivan restricciones y triggers (por ejemplo, el que impide borrar la bitácora) mientras se vacía
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR
        SELECT sc.name, tb.name FROM sys.tables tb JOIN sys.schemas sc ON sc.schema_id = tb.schema_id WHERE tb.is_ms_shipped = 0;
    OPEN c; FETCH NEXT FROM c INTO @s, @t;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'ALTER TABLE ' + QUOTENAME(@s) + N'.' + QUOTENAME(@t) + N' NOCHECK CONSTRAINT ALL;';
        IF EXISTS (SELECT 1 FROM sys.triggers WHERE parent_id = OBJECT_ID(QUOTENAME(@s) + N'.' + QUOTENAME(@t)))
            SET @sql += N' ALTER TABLE ' + QUOTENAME(@s) + N'.' + QUOTENAME(@t) + N' DISABLE TRIGGER ALL;';
        EXEC sp_executesql @sql;
        FETCH NEXT FROM c INTO @s, @t;
    END
    CLOSE c; DEALLOCATE c;

    -- 2) Se vacían las tablas de datos y se reinicia su numeración
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR
        SELECT sc.name, tb.name FROM sys.tables tb JOIN sys.schemas sc ON sc.schema_id = tb.schema_id
        WHERE tb.is_ms_shipped = 0 AND tb.name NOT IN (SELECT Nombre FROM @Conservar) ORDER BY tb.name;
    OPEN c; FETCH NEXT FROM c INTO @s, @t;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'DELETE FROM ' + QUOTENAME(@s) + N'.' + QUOTENAME(@t) + N';';
        EXEC sp_executesql @sql;
        SET @n = @@ROWCOUNT;
        IF @n > 0 PRINT N'  vaciada ' + @t + N': ' + CAST(@n AS NVARCHAR(20)) + N' fila(s)';
        IF EXISTS (SELECT 1 FROM sys.identity_columns WHERE object_id = OBJECT_ID(QUOTENAME(@s) + N'.' + QUOTENAME(@t)) AND last_value IS NOT NULL)
        BEGIN
            SET @sql = N'DBCC CHECKIDENT (''' + QUOTENAME(@s) + N'.' + QUOTENAME(@t) + N''', RESEED, 0) WITH NO_INFOMSGS;';
            EXEC sp_executesql @sql;
        END
        FETCH NEXT FROM c INTO @s, @t;
    END
    CLOSE c; DEALLOCATE c;

    -- 2b) Los códigos propios (CT-0001, GIR-1, CL-0001...) también vuelven a empezar en 1 en las tablas que se vaciaron
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR
        SELECT sc.name, sq.name FROM sys.sequences sq JOIN sys.schemas sc ON sc.schema_id = sq.schema_id
        WHERE sq.name LIKE N'seq[_]Codigo[_]%' AND SUBSTRING(sq.name, 12, 200) NOT IN (SELECT Nombre FROM @Conservar);
    OPEN c; FETCH NEXT FROM c INTO @s, @t;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'ALTER SEQUENCE ' + QUOTENAME(@s) + N'.' + QUOTENAME(@t) + N' RESTART WITH 1;';
        EXEC sp_executesql @sql;
        FETCH NEXT FROM c INTO @s, @t;
    END
    CLOSE c; DEALLOCATE c;

    -- 3) Cuentas de usuario: se crean o actualizan las de la lista
    UPDATE Usuario SET Cedula = NULL;

    UPDATE u SET
        IdRol = r.IdRol, Nombre = t.Nombre, PasswordHash = t.Hash, Activo = t.Activo,
        IntentosFallidos = 0, BloqueadoHasta = NULL, FechaBloqueo = NULL, UltimoAcceso = NULL, IdCliente = NULL, Foto = NULL,
        Telefono = t.Telefono, Cedula = t.Cedula, FechaNacimiento = t.Nacimiento, Direccion = t.Direccion,
        EstadoCivil = t.EstadoCivil, GradoAcademico = t.Grado, Salario = t.Salario
    FROM Usuario u
    INNER JOIN #U t ON t.Correo = u.Correo
    INNER JOIN Rol r ON r.Nombre COLLATE Latin1_General_CI_AI = t.Rol;

    INSERT Usuario (IdRol, Nombre, Correo, PasswordHash, Activo, IntentosFallidos, Telefono, Cedula, FechaNacimiento, Direccion,
                    EstadoCivil, GradoAcademico, Salario, FechaCreacion)
    SELECT r.IdRol, t.Nombre, t.Correo, t.Hash, t.Activo, 0, t.Telefono, t.Cedula, t.Nacimiento, t.Direccion,
           t.EstadoCivil, t.Grado, t.Salario, SYSUTCDATETIME()
    FROM #U t
    INNER JOIN Rol r ON r.Nombre COLLATE Latin1_General_CI_AI = t.Rol
    WHERE NOT EXISTS (SELECT 1 FROM Usuario u WHERE u.Correo = t.Correo);

    SELECT @IdAdmin = IdUsuario FROM Usuario WHERE Correo = 'admin@radifaxcr.com';
    IF @IdAdmin IS NULL THROW 50002, 'No se pudo crear la cuenta admin@radifaxcr.com.', 1;

    -- 4) Tablas conservadas que apuntan a cuentas que se van a eliminar: pasan a NULL (o al administrador si no admite NULL)
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR
        SELECT OBJECT_SCHEMA_NAME(fk.parent_object_id), OBJECT_NAME(fk.parent_object_id), col.name, col.is_nullable
        FROM sys.foreign_keys fk
        JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
        WHERE fk.referenced_object_id = OBJECT_ID(N'dbo.Usuario') AND fk.parent_object_id <> OBJECT_ID(N'dbo.Usuario')
          AND OBJECT_NAME(fk.parent_object_id) IN (SELECT Nombre FROM @Conservar);
    DECLARE @col SYSNAME, @nulo BIT;
    OPEN c; FETCH NEXT FROM c INTO @s, @t, @col, @nulo;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'UPDATE ' + QUOTENAME(@s) + N'.' + QUOTENAME(@t) + N' SET ' + QUOTENAME(@col) + N' = ' +
                   CASE WHEN @nulo = 1 THEN N'NULL' ELSE CAST(@IdAdmin AS NVARCHAR(20)) END +
                   N' WHERE ' + QUOTENAME(@col) + N' IS NOT NULL AND ' + QUOTENAME(@col) +
                   N' NOT IN (SELECT IdUsuario FROM dbo.Usuario WHERE Correo IN (SELECT Correo FROM #U));';
        EXEC sp_executesql @sql;
        FETCH NEXT FROM c INTO @s, @t, @col, @nulo;
    END
    CLOSE c; DEALLOCATE c;

    DELETE FROM Usuario WHERE Correo NOT IN (SELECT Correo FROM #U);
    PRINT N'  cuentas eliminadas que no estaban en la lista: ' + CAST(@@ROWCOUNT AS NVARCHAR(20));

    -- 5) Se reactivan restricciones (validando) y triggers
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR
        SELECT sc.name, tb.name FROM sys.tables tb JOIN sys.schemas sc ON sc.schema_id = tb.schema_id WHERE tb.is_ms_shipped = 0;
    OPEN c; FETCH NEXT FROM c INTO @s, @t;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'ALTER TABLE ' + QUOTENAME(@s) + N'.' + QUOTENAME(@t) + N' WITH CHECK CHECK CONSTRAINT ALL;';
        IF EXISTS (SELECT 1 FROM sys.triggers WHERE parent_id = OBJECT_ID(QUOTENAME(@s) + N'.' + QUOTENAME(@t)))
            SET @sql += N' ALTER TABLE ' + QUOTENAME(@s) + N'.' + QUOTENAME(@t) + N' ENABLE TRIGGER ALL;';
        EXEC sp_executesql @sql;
        FETCH NEXT FROM c INTO @s, @t;
    END
    CLOSE c; DEALLOCATE c;

    COMMIT TRANSACTION;
    DROP TABLE #U;
    PRINT N'LISTO: datos borrados y cuentas de prueba creadas.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @msg NVARCHAR(2000) = ERROR_MESSAGE();
    RAISERROR (N'FALLÓ el reinicio, no se cambió nada: %s', 16, 1, @msg);
END CATCH
