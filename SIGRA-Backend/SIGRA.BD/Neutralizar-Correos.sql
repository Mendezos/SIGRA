/*
Neutralizar-Correos.sql

Cambia el DOMINIO de todos los correos guardados en la base por uno que no existe (por defecto radifaxcrrr.com),
para que ningún aviso del sistema llegue a una persona real. Se conserva la parte de antes de la arroba:
admin@radifaxcr.com -> admin@radifaxcrrr.com, maria@gmail.com -> maria@radifaxcrrr.com.

Columnas que cambia: Usuario.Correo, Cliente.Correo, ContactoEmpresa.Correo, Prospecto.Correo, Proveedor.Correo,
ReporteProgramado.Correo, TicketGestion.Correo, Encuesta.CorreoDestino y CorreoPendiente.Destinatario (la cola de envío).

- Es seguro correrlo varias veces: lo que ya termina en el dominio nuevo no se toca.
- Si dos cuentas quedarían con el mismo correo (restricción UNIQUE de Usuario), la segunda recibe el Id: parte.IdUsuario@dominio.
- Corre en una sola transacción: si algo falla, no se cambia nada.
- NO se puede deshacer (los correos originales no se guardan). Para volver a empezar se usa Reiniciar-Datos.cjs.

Se ejecuta con Neutralizar-Correos.cjs, que pide confirmación y tiene vista previa (--vista-previa).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Dominio VARCHAR(100) = '$(Dominio)';
DECLARE @SoloVista BIT = $(SoloVista);
DECLARE @Sufijo VARCHAR(101) = '@' + @Dominio;
DECLARE @Resumen TABLE (Tabla SYSNAME, Columna SYSNAME, Cambiados INT);

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1) Usuario (tiene restricción UNIQUE sobre Correo)
    SELECT IdUsuario,
           Correo AS Antes,
           LEFT(Correo, CHARINDEX('@', Correo) - 1) AS Parte,
           ROW_NUMBER() OVER (PARTITION BY LEFT(Correo, CHARINDEX('@', Correo) - 1) ORDER BY IdUsuario) AS N
    INTO #Usuarios
    FROM dbo.Usuario
    WHERE CHARINDEX('@', Correo) > 1
      AND Correo NOT LIKE '%' + @Sufijo;

    UPDATE u
    SET Correo = a.Parte
               + CASE WHEN a.N = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Usuario x WHERE x.Correo = a.Parte + @Sufijo)
                      THEN '' ELSE '.' + CAST(a.IdUsuario AS VARCHAR(12)) END
               + @Sufijo
    FROM dbo.Usuario u
    INNER JOIN #Usuarios a ON a.IdUsuario = u.IdUsuario
    WHERE LEN(a.Parte) + LEN(@Sufijo) + 13 <= 150;

    INSERT @Resumen (Tabla, Columna, Cambiados) VALUES ('Usuario', 'Correo', @@ROWCOUNT);

    -- 2) Las demás tablas (sin restricción UNIQUE). Solo se procesan las columnas que existen en esta base.
    DECLARE @Otras TABLE (Tabla SYSNAME, Columna SYSNAME);
    INSERT @Otras (Tabla, Columna) VALUES
        ('Cliente', 'Correo'), ('ContactoEmpresa', 'Correo'), ('Prospecto', 'Correo'), ('Proveedor', 'Correo'),
        ('ReporteProgramado', 'Correo'), ('TicketGestion', 'Correo'), ('Encuesta', 'CorreoDestino'),
        ('CorreoPendiente', 'Destinatario');

    DECLARE @T SYSNAME, @C SYSNAME, @sql NVARCHAR(MAX), @n INT;
    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT Tabla, Columna FROM @Otras;
    OPEN cur;
    FETCH NEXT FROM cur INTO @T, @C;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF COL_LENGTH('dbo.' + @T, @C) IS NOT NULL
        BEGIN
            SET @sql = N'UPDATE dbo.' + QUOTENAME(@T)
                     + N' SET ' + QUOTENAME(@C) + N' = LEFT(' + QUOTENAME(@C) + N', CHARINDEX(''@'', ' + QUOTENAME(@C) + N') - 1) + @S'
                     + N' WHERE CHARINDEX(''@'', ' + QUOTENAME(@C) + N') > 1'
                     + N' AND ' + QUOTENAME(@C) + N' NOT LIKE ''%'' + @S'
                     + N' AND CHARINDEX(''@'', ' + QUOTENAME(@C) + N') - 1 + LEN(@S) <= 150;'
                     + N' SET @N = @@ROWCOUNT;';
            EXEC sp_executesql @sql, N'@S VARCHAR(101), @N INT OUTPUT', @S = @Sufijo, @N = @n OUTPUT;
            INSERT @Resumen (Tabla, Columna, Cambiados) VALUES (@T, @C, @n);
        END
        FETCH NEXT FROM cur INTO @T, @C;
    END
    CLOSE cur;
    DEALLOCATE cur;

    -- 3) Cuentas de usuario: antes y después
    SELECT a.Antes AS CorreoAnterior, u.Correo AS CorreoNuevo
    FROM #Usuarios a
    INNER JOIN dbo.Usuario u ON u.IdUsuario = a.IdUsuario
    ORDER BY a.IdUsuario;

    IF @SoloVista = 1
    BEGIN
        ROLLBACK TRANSACTION;
        PRINT 'VISTA PREVIA: no se cambió nada. Los números son lo que se cambiaría.';
    END
    ELSE
    BEGIN
        COMMIT TRANSACTION;
        PRINT 'Listo: los correos ahora terminan en ' + @Sufijo + '.';
    END

    SELECT Tabla, Columna, Cambiados FROM @Resumen ORDER BY Tabla;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
