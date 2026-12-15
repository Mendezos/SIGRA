-- Depuración de datos de prueba (revisión final del Sprint 4, observación 2).
-- Quita de la base los registros que se crearon para probar: cuentas de desarrollo con correos personales,
-- cuentas, roles, giras, equipos, clientes, prospectos y contratos con textos de prueba; y corrige datos
-- que quedaron incoherentes (frecuencias, giras cerradas en cero minutos y renovaciones con días sin cubrir).
-- Es idempotente: se puede ejecutar varias veces y solo cambia lo que todavía tenga datos de prueba.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Hoy DATE = CONVERT(DATE, SYSDATETIMEOFFSET() AT TIME ZONE 'Central America Standard Time');

-------------------------------------------------------------------------------------------------
-- 1) Cuentas de prueba del equipo de Radifax: nombres y correos corporativos (antes decían "prueba").
-------------------------------------------------------------------------------------------------
DECLARE @Renombres TABLE (CorreoViejo VARCHAR(150), CorreoNuevo VARCHAR(150), NombreNuevo NVARCHAR(150));
INSERT INTO @Renombres VALUES
    ('jorge.prueba@radifaxcr.com',       'jorge.montero@radifaxcr.com',   N'Jorge Luis Montero'),
    ('ignacio.prueba@radifaxcr.com',     'ignacio.lopez@radifaxcr.com',   N'Ignacio López'),
    ('alejandro.prueba@radifaxcr.com',   'alejandro.arias@radifaxcr.com', N'Alejandro Arias'),
    ('coordinador.prueba@radifaxcr.com', 'andres.vargas@radifaxcr.com',   N'Andrés Vargas Solano'),
    ('vendedor.inactivo@radifaxcr.com',  'paula.rojas@radifaxcr.com',     N'Paula Rojas Chaves');

UPDATE u SET u.Correo = r.CorreoNuevo, u.Nombre = r.NombreNuevo
FROM Usuario u
INNER JOIN @Renombres r ON r.CorreoViejo = u.Correo
WHERE NOT EXISTS (SELECT 1 FROM Usuario x WHERE x.Correo = r.CorreoNuevo);

-------------------------------------------------------------------------------------------------
-- 2) Cuentas de desarrollo (correos personales) y cuentas genéricas de prueba.
--    Se borran si no tienen movimientos; si los tienen, se desactivan y se les quita el dato personal
--    (el historial y la auditoría siguen apuntando al mismo IdUsuario).
--    Solo se hace si queda al menos otro Administrador del sistema activo, para no dejar la base sin acceso.
-------------------------------------------------------------------------------------------------
DECLARE @Retirar TABLE (IdUsuario INT PRIMARY KEY);
INSERT INTO @Retirar (IdUsuario)
SELECT u.IdUsuario
FROM Usuario u
WHERE u.IdCliente IS NULL
  AND (   u.Correo LIKE '%@gmail.com' OR u.Correo LIKE '%@hotmail.com' OR u.Correo LIKE '%@outlook.com'
       OR u.Correo LIKE '%@yahoo.com' OR u.Correo LIKE '%.test' OR u.Correo LIKE '%@ejemplo.%'
       OR u.Nombre LIKE N'%(desarrollo)%' OR u.Nombre LIKE N'%prueba%' OR u.Nombre LIKE N'%demo%');

IF EXISTS (
    SELECT 1 FROM Usuario u INNER JOIN Rol r ON r.IdRol = u.IdRol
    WHERE u.Activo = 1 AND r.Nombre COLLATE Latin1_General_CI_AI = N'Administrador del sistema'
      AND u.IdUsuario NOT IN (SELECT IdUsuario FROM @Retirar))
BEGIN
    DECLARE @Id INT;
    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT IdUsuario FROM @Retirar;
    OPEN cur;
    FETCH NEXT FROM cur INTO @Id;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DELETE FROM Usuario WHERE IdUsuario = @Id;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            -- Tiene registros asociados: se conserva el Id, sin datos personales y sin acceso.
            UPDATE Usuario
            SET Activo = 0,
                Nombre = N'Cuenta retirada ' + CAST(@Id AS NVARCHAR(10)),
                Correo = 'retirada.' + CAST(@Id AS VARCHAR(10)) + '@radifaxcr.com',
                Telefono = NULL, Cedula = NULL, FechaNacimiento = NULL, Direccion = NULL,
                EstadoCivil = NULL, GradoAcademico = NULL, Salario = NULL, Foto = NULL
            WHERE IdUsuario = @Id;
        END CATCH;
        FETCH NEXT FROM cur INTO @Id;
    END;
    CLOSE cur;
    DEALLOCATE cur;
END;

-- Las cuentas retiradas se numeran en orden (01, 02...), sin mostrar el identificador interno.
;WITH r AS (
    SELECT IdUsuario, RIGHT('00' + CAST(ROW_NUMBER() OVER (ORDER BY IdUsuario) AS VARCHAR(3)), 2) AS N
    FROM Usuario WHERE Nombre LIKE N'Cuenta retirada %' AND Correo LIKE 'retirada.%@radifaxcr.com'
)
UPDATE u SET Nombre = N'Cuenta retirada ' + r.N, Correo = 'retirada.' + r.N + '@radifaxcr.com'
FROM Usuario u INNER JOIN r ON r.IdUsuario = u.IdUsuario
WHERE u.Nombre <> N'Cuenta retirada ' + r.N;

-------------------------------------------------------------------------------------------------
-- 3) Roles de prueba: se borran (con sus permisos) si nadie los tiene asignados.
-------------------------------------------------------------------------------------------------
DELETE rp FROM RolPermiso rp
INNER JOIN Rol r ON r.IdRol = rp.IdRol
WHERE (r.Nombre LIKE N'%prueba%' OR r.Nombre LIKE N'%demo%')
  AND NOT EXISTS (SELECT 1 FROM Usuario u WHERE u.IdRol = r.IdRol);

DELETE r FROM Rol r
WHERE (r.Nombre LIKE N'%prueba%' OR r.Nombre LIKE N'%demo%')
  AND NOT EXISTS (SELECT 1 FROM Usuario u WHERE u.IdRol = r.IdRol)
  AND NOT EXISTS (SELECT 1 FROM RolPermiso rp WHERE rp.IdRol = r.IdRol);

-------------------------------------------------------------------------------------------------
-- 4) Clientes, prospectos y contactos con nombre de prueba.
-------------------------------------------------------------------------------------------------
DECLARE @Empresas TABLE (Vieja NVARCHAR(200), Nueva NVARCHAR(200));
INSERT INTO @Empresas VALUES
    (N'PRUEBA Logistica SA',   N'Logística del Norte S.A.'),
    (N'Transportes Demo S.A',  N'Transportes del Pacífico S.A.'),
    (N'Transportes Demo S.A.', N'Transportes del Pacífico S.A.'),
    (N'Prueba',                N'Comercial San Rafael S.A.');

UPDATE c SET c.Empresa = e.Nueva FROM Cliente c INNER JOIN @Empresas e ON e.Vieja = c.Empresa;
UPDATE p SET p.Empresa = e.Nueva FROM Prospecto p INNER JOIN @Empresas e ON e.Vieja = p.Empresa;
UPDATE ci SET ci.Empresa = e.Nueva FROM ContactoInicial ci INNER JOIN @Empresas e ON e.Vieja = ci.Empresa;

-- Cualquier otro nombre con la palabra de prueba al inicio pierde el prefijo.
UPDATE Cliente   SET Empresa = LTRIM(SUBSTRING(Empresa, 7, 200)) WHERE Empresa LIKE N'PRUEBA %';
UPDATE Prospecto SET Empresa = LTRIM(SUBSTRING(Empresa, 7, 200)) WHERE Empresa LIKE N'PRUEBA %';

UPDATE Cliente         SET Contacto = REPLACE(Contacto, N'Prueba', N'Rodríguez') WHERE Contacto LIKE N'%Prueba%';
UPDATE Prospecto       SET Contacto = REPLACE(Contacto, N'Prueba', N'Rodríguez') WHERE Contacto LIKE N'%Prueba%';
UPDATE ContactoEmpresa SET Nombre   = REPLACE(Nombre,   N'Prueba', N'Rodríguez') WHERE Nombre   LIKE N'%Prueba%';
UPDATE ContactoInicial SET Contacto = REPLACE(Contacto, N'Prueba', N'Rodríguez') WHERE Contacto LIKE N'%Prueba%';

-------------------------------------------------------------------------------------------------
-- 5) Giras y equipos con nombre de prueba.
-------------------------------------------------------------------------------------------------
UPDATE Gira SET Nombre = UPPER(LEFT(LTRIM(SUBSTRING(Nombre, 7, 200)), 1)) + SUBSTRING(LTRIM(SUBSTRING(Nombre, 7, 200)), 2, 200)
WHERE Nombre LIKE N'PRUEBA %';

UPDATE e SET e.NumeroSerie = 'RFX-' + SUBSTRING(e.NumeroSerie, 8, 100)
FROM Equipo e
WHERE e.NumeroSerie LIKE 'PRUEBA-%'
  AND NOT EXISTS (SELECT 1 FROM Equipo x WHERE x.NumeroSerie = 'RFX-' + SUBSTRING(e.NumeroSerie, 8, 100));

-------------------------------------------------------------------------------------------------
-- 6) Contratos: condiciones escritas para la carga de prueba pasan a texto de negocio.
-------------------------------------------------------------------------------------------------
DECLARE @Textos TABLE (Viejo NVARCHAR(400), Nuevo NVARCHAR(400));
INSERT INTO @Textos VALUES
    (N'Vence pronto: sirve para probar la renovación.', N'Incluye mantenimiento preventivo trimestral.'),
    (N'Contrato que ya venció: sirve para ver el estado Vencido y la renovación de un contrato vencido.', N'Alquiler de radios portátiles para la temporada de cosecha. Entrega y retiro de equipos en finca.'),
    (N'Se renueva en esta carga para mostrar el estado Renovado.', N'Incluye cargadores de escritorio.'),
    (N'Contrato que se cancela en esta carga para mostrar el estado Cancelado.', N'Radios móviles para la flotilla de reparto. Cancelado por cierre de la sucursal del cliente.'),
    (N'Contrato en borrador, pendiente de firma: sirve para probar editar el borrador y activarlo con el documento firmado.', N'Radios portátiles y repetidora para la planta de producción, pendiente de firma del representante legal.'),
    (N'Renovación: Prueba', N'Renovación: según solicitud del cliente.');

DECLARE @Viejo NVARCHAR(400), @Nuevo NVARCHAR(400);
DECLARE curT CURSOR LOCAL FAST_FORWARD FOR SELECT Viejo, Nuevo FROM @Textos;
OPEN curT;
FETCH NEXT FROM curT INTO @Viejo, @Nuevo;
WHILE @@FETCH_STATUS = 0
BEGIN
    UPDATE Contrato SET Condiciones = REPLACE(Condiciones, @Viejo, @Nuevo) WHERE Condiciones LIKE N'%' + @Viejo + N'%';
    UPDATE Contrato SET ContenidoContrato = REPLACE(ContenidoContrato, @Viejo, @Nuevo) WHERE ContenidoContrato LIKE N'%' + @Viejo + N'%';
    FETCH NEXT FROM curT INTO @Viejo, @Nuevo;
END;
CLOSE curT;
DEALLOCATE curT;

UPDATE Contrato SET Condiciones = N'Alquiler de radios portátiles para el personal operativo del cliente.'
WHERE LTRIM(RTRIM(Condiciones)) IN (N'Prueba', N'prueba', N'Demo', N'Test');

-- Renovaciones que empezaban días después del vencimiento del contrato anterior: el servicio fue continuo,
-- así que la renovación arranca al día siguiente del vencimiento (la regla nueva ya lo exige al renovar).
UPDATE n SET n.FechaInicio = DATEADD(DAY, 1, o.FechaVencimiento)
FROM Contrato n
INNER JOIN Contrato o ON o.IdContrato = n.IdContratoOrigen
WHERE n.Estado <> 'Cancelado'
  AND n.FechaInicio > DATEADD(DAY, 1, o.FechaVencimiento)
  AND DATEDIFF(DAY, o.FechaVencimiento, n.FechaInicio) <= 31
  AND DATEADD(DAY, 1, o.FechaVencimiento) < n.FechaVencimiento;

-------------------------------------------------------------------------------------------------
-- 7) Frecuencias: formato "NNN.ddd MHz" y banda acorde al valor (p. ej. 450.95 no es de la banda de 900 MHz).
-------------------------------------------------------------------------------------------------
DECLARE @Frec TABLE (IdSolicitud INT PRIMARY KEY, Mhz DECIMAL(10,4));
INSERT INTO @Frec
SELECT IdSolicitud, TRY_CONVERT(DECIMAL(10,4), REPLACE(LTRIM(RTRIM(REPLACE(REPLACE(Frecuencia, 'MHz', ''), 'mhz', ''))), ',', '.'))
FROM SolicitudFrecuencia
WHERE Frecuencia IS NOT NULL;

UPDATE s SET s.Frecuencia = FORMAT(f.Mhz, '0.000', 'en-US') + ' MHz'
FROM SolicitudFrecuencia s INNER JOIN @Frec f ON f.IdSolicitud = s.IdSolicitud
WHERE f.Mhz BETWEEN 30 AND 3000 AND s.Frecuencia <> FORMAT(f.Mhz, '0.000', 'en-US') + ' MHz';

UPDATE s SET s.Banda = CASE
        WHEN f.Mhz < 300 THEN 'VHF'
        WHEN f.Mhz BETWEEN 698 AND 806 THEN '700 MHz'
        WHEN f.Mhz > 806 AND f.Mhz <= 870 THEN '800 MHz'
        WHEN f.Mhz BETWEEN 890 AND 960 THEN '900 MHz'
        ELSE 'UHF' END
FROM SolicitudFrecuencia s INNER JOIN @Frec f ON f.IdSolicitud = s.IdSolicitud
WHERE f.Mhz BETWEEN 30 AND 1000
  AND NOT (   (s.Banda = 'VHF'     AND f.Mhz BETWEEN 30 AND 300)
           OR (s.Banda = 'UHF'     AND f.Mhz BETWEEN 300 AND 1000)
           OR (s.Banda = '700 MHz' AND f.Mhz BETWEEN 698 AND 806)
           OR (s.Banda = '800 MHz' AND f.Mhz BETWEEN 806 AND 870)
           OR (s.Banda = '900 MHz' AND f.Mhz BETWEEN 890 AND 960));

-------------------------------------------------------------------------------------------------
-- 8) Giras cerradas por la carga automática en menos de un minuto: no tienen una hora real de salida
--    ni de regreso. Se registran como ingreso manual con el horario planificado y la duración estimada.
-------------------------------------------------------------------------------------------------
UPDATE Gira
SET FechaSalidaReal = DATEADD(HOUR, 6, FechaInicio),
    FechaRegresoReal = DATEADD(MINUTE, ISNULL(NULLIF(MinutosEstimadosCierre, 0), 240), DATEADD(HOUR, 6, FechaInicio)),
    SalidaIngresadaManual = 1,
    RegresoIngresadoManual = 1
WHERE Estado = 'Cerrada'
  AND FechaSalidaReal IS NOT NULL AND FechaRegresoReal IS NOT NULL
  AND DATEDIFF(SECOND, FechaSalidaReal, FechaRegresoReal) < 60;
