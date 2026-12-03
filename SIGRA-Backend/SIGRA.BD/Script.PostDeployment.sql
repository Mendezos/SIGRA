/*
Datos semilla para poder probar GUA-013 a GUA-017 de punta a punta.
Idempotente: se puede volver a publicar el proyecto sin duplicar filas.
*/

SET NOCOUNT ON;

-- 1) Roles (deben coincidir exactamente con los nombres usados en el frontend y en [Authorize(Roles = "...")])
DECLARE @Roles TABLE (Nombre VARCHAR(100), Descripcion VARCHAR(250));
INSERT INTO @Roles (Nombre, Descripcion) VALUES
    (N'Administrador del sistema', N'Acceso total a todos los módulos: configuración, seguridad, roles y permisos.'),
    (N'Gerente', N'Acceso de solo lectura a los módulos operativos y reportes de la empresa.'),
    (N'Coordinador técnico', N'Coordina tickets, giras y asignación de técnicos e inventario de equipos.'),
    (N'Técnico', N'Ejecuta tickets de servicio técnico y reporta el estado de los equipos en campo.'),
    (N'Vendedor / Ejecutivo de cuenta', N'Gestiona contratos, clientes, prospectos (CRM) y frecuencias de radio.');

INSERT INTO Rol (Nombre, Descripcion, Activo)
SELECT n.Nombre, n.Descripcion, 1
FROM @Roles n
WHERE NOT EXISTS (SELECT 1 FROM Rol r WHERE r.Nombre COLLATE Latin1_General_CI_AI = n.Nombre);

-- 2) Módulos: catálogo real (antes solo existían como números documentados en comentarios del frontend).
-- IdModulo debe coincidir con MODULE_KEY_TO_ID del frontend: src/data/roleCapabilities.js
DECLARE @Modulos TABLE (IdModulo INT, Nombre VARCHAR(100));
INSERT INTO @Modulos (IdModulo, Nombre) VALUES
    (1, N'Usuarios y accesos'),
    (2, N'Tickets de servicio técnico'),
    (3, N'Alquiler de radios y repetidoras'),
    (4, N'Inventario de equipos'),
    (5, N'Dashboard y reportes'),
    (6, N'Agente de inteligencia artificial'),
    (7, N'Contratos y facturación'),
    (8, N'Giras y planificación de rutas'),
    (9, N'CRM y prospectos'),
    (10, N'Clientes'),
    (11, N'Frecuencias de radio');

INSERT INTO Modulo (IdModulo, Nombre, Activo)
SELECT m.IdModulo, m.Nombre, 1
FROM @Modulos m
WHERE NOT EXISTS (SELECT 1 FROM Modulo mo WHERE mo.IdModulo = m.IdModulo);

INSERT INTO Permiso (IdModulo)
SELECT m.IdModulo
FROM @Modulos m
WHERE NOT EXISTS (SELECT 1 FROM Permiso p WHERE p.IdModulo = m.IdModulo);

-- 3) Permisos por rol (Lectura, Escritura, Edicion, Eliminacion) — replica roleCapabilities.js del frontend
DECLARE @RolPermisoSeed TABLE (
    RolNombre   VARCHAR(100),
    IdModulo    INT,
    Lectura     BIT,
    Escritura   BIT,
    Edicion     BIT,
    Eliminacion BIT
);

INSERT INTO @RolPermisoSeed (RolNombre, IdModulo, Lectura, Escritura, Edicion, Eliminacion)
VALUES
    -- Administrador del sistema: acceso total a los 11 módulos
    (N'Administrador del sistema', 1, 1, 1, 1, 1),
    (N'Administrador del sistema', 2, 1, 1, 1, 1),
    (N'Administrador del sistema', 3, 1, 1, 1, 1),
    (N'Administrador del sistema', 4, 1, 1, 1, 1),
    (N'Administrador del sistema', 5, 1, 1, 1, 1),
    (N'Administrador del sistema', 6, 1, 1, 1, 1),
    (N'Administrador del sistema', 7, 1, 1, 1, 1),
    (N'Administrador del sistema', 8, 1, 1, 1, 1),
    (N'Administrador del sistema', 9, 1, 1, 1, 1),
    (N'Administrador del sistema', 10, 1, 1, 1, 1),
    (N'Administrador del sistema', 11, 1, 1, 1, 1),

    -- Gerente: solo lectura, todos los módulos menos IA (que es exclusivo del administrador)
    (N'Gerente', 1, 1, 0, 0, 0),
    (N'Gerente', 2, 1, 0, 0, 0),
    (N'Gerente', 3, 1, 0, 0, 0),
    (N'Gerente', 4, 1, 0, 0, 0),
    (N'Gerente', 5, 1, 0, 0, 0),
    (N'Gerente', 7, 1, 0, 0, 0),
    (N'Gerente', 8, 1, 0, 0, 0),
    (N'Gerente', 9, 1, 0, 0, 0),
    (N'Gerente', 10, 1, 0, 0, 0),
    (N'Gerente', 11, 1, 0, 0, 0),

    -- Coordinador técnico
    (N'Coordinador técnico', 2, 1, 1, 1, 1),
    (N'Coordinador técnico', 3, 1, 1, 1, 0),
    (N'Coordinador técnico', 4, 1, 1, 1, 0),
    (N'Coordinador técnico', 5, 1, 0, 0, 0),
    (N'Coordinador técnico', 8, 1, 1, 1, 1),
    (N'Coordinador técnico', 10, 1, 0, 0, 0),

    -- Técnico
    (N'Técnico', 2, 1, 1, 1, 0),
    (N'Técnico', 3, 1, 1, 1, 0),
    (N'Técnico', 4, 1, 1, 1, 0),
    (N'Técnico', 5, 1, 0, 0, 0),
    (N'Técnico', 8, 1, 0, 0, 0),

    -- Vendedor / Ejecutivo de cuenta
    (N'Vendedor / Ejecutivo de cuenta', 3, 1, 1, 1, 0),
    (N'Vendedor / Ejecutivo de cuenta', 5, 1, 0, 0, 0),
    (N'Vendedor / Ejecutivo de cuenta', 7, 1, 1, 1, 0),
    (N'Vendedor / Ejecutivo de cuenta', 8, 1, 0, 0, 0),
    (N'Vendedor / Ejecutivo de cuenta', 9, 1, 1, 1, 1),
    (N'Vendedor / Ejecutivo de cuenta', 10, 1, 1, 1, 0),
    (N'Vendedor / Ejecutivo de cuenta', 11, 1, 1, 1, 0);

INSERT INTO RolPermiso (IdRol, IdPermiso, Lectura, Escritura, Edicion, Eliminacion)
SELECT r.IdRol, p.IdPermiso, s.Lectura, s.Escritura, s.Edicion, s.Eliminacion
FROM @RolPermisoSeed s
INNER JOIN Rol r ON r.Nombre COLLATE Latin1_General_CI_AI = s.RolNombre
INNER JOIN Permiso p ON p.IdModulo = s.IdModulo
WHERE NOT EXISTS (
    SELECT 1 FROM RolPermiso rp WHERE rp.IdRol = r.IdRol AND rp.IdPermiso = p.IdPermiso
);

-- 4) Política de seguridad inicial (obligatoria: el login falla si no existe ninguna activa)
IF NOT EXISTS (SELECT 1 FROM PoliticaSeguridad WHERE Activa = 1)
BEGIN
    INSERT INTO PoliticaSeguridad
        (MinutosInactividad, MaxIntentosFallidos, LongitudMinimaPassword, MinutosBloqueo, VigenciaEnlaceMinutos, IdUsuarioCreador, Activa)
    VALUES
        (30, 5, 8, 15, 30, NULL, 1);
END

-- 5) Usuarios de prueba (mismas cuentas que ya usaba el prototipo de frontend en Auth.jsx)
-- Contraseñas en texto plano (solo para pruebas manuales), ya hasheadas con BCrypt abajo:
--   ricardo.infante@radifaxcr.com  / RadifaxCR2026
--   maria.ceciliano@radifaxcr.com  / Coord#2026
--   kimberly.sanchez@radifaxcr.com / Ventas#2026
--   adriana.mora@radifaxcr.com     / Gerencia#2026
--   admin@radifaxcr.com            / Admin#2026
DECLARE @Usuarios TABLE (
    Correo       VARCHAR(150),
    Nombre       VARCHAR(150),
    RolNombre    VARCHAR(100),
    PasswordHash VARCHAR(255)
);

INSERT INTO @Usuarios (Correo, Nombre, RolNombre, PasswordHash) VALUES
    (N'ricardo.infante@radifaxcr.com', N'Ricardo Infante', N'Técnico', '$2a$12$Ksu6VTKkzjpsV7nhvq3Gg.VuvrS8yMiwAGKCnh/pxueeZ7eR0OGMy'),
    (N'maria.ceciliano@radifaxcr.com', N'María Fernanda Ceciliano', N'Coordinador técnico', '$2a$12$UMF.EBZ4Bft4Apkvh3tI/.qcqLbgzlkGgLJTB2Ayqmp/sOympz9bq'),
    (N'kimberly.sanchez@radifaxcr.com', N'Kimberly Sánchez', N'Vendedor / Ejecutivo de cuenta', '$2a$12$NiALQc5ejgRFrzOSYgLd0OHGhaNB07k1Oz6vvDqF34eR5D18e9Pqi'),
    (N'adriana.mora@radifaxcr.com', N'Adriana Mora Quirós', N'Gerente', '$2a$12$8btPNda6tJ4wSnXWJvhoEOJC6qtiFeG/fMAR4pANcuk.X5rlNsN4i'),
    (N'admin@radifaxcr.com', N'Administrador Radifax', N'Administrador del sistema', '$2a$12$wcAHhIRfABU/om0sYu9IHO6zy5d0NxVjZOtzVWaaJSlqEkrAqYSKO');

INSERT INTO Usuario (IdRol, Nombre, Correo, PasswordHash, Activo, IntentosFallidos)
SELECT r.IdRol, u.Nombre, u.Correo, u.PasswordHash, 1, 0
FROM @Usuarios u
INNER JOIN Rol r ON r.Nombre COLLATE Latin1_General_CI_AI = u.RolNombre
WHERE NOT EXISTS (SELECT 1 FROM Usuario ex WHERE ex.Correo = u.Correo);


-- 6) Datos personales de ejemplo para las cuentas de prueba (solo se completan los que estan vacios)
DECLARE @DatosCuentas TABLE (
    Correo VARCHAR(150), Cedula VARCHAR(20), FechaNacimiento DATE, Direccion VARCHAR(300),
    EstadoCivil VARCHAR(50), GradoAcademico VARCHAR(100), Salario DECIMAL(18,2)
);

INSERT INTO @DatosCuentas VALUES
    ('admin@radifaxcr.com',            '101110111', '1985-03-12', N'San José, Escazú',          N'Soltero/a',   N'Licenciatura',              1500000),
    ('adriana.mora@radifaxcr.com',     '112220222', '1980-07-21', N'Heredia, Barva',            N'Casado/a',    N'Maestría',                  2100000),
    ('maria.ceciliano@radifaxcr.com',  '303330333', '1992-11-05', N'Cartago, Paraíso',          N'Soltero/a',   N'Bachillerato universitario',1300000),
    ('ricardo.infante@radifaxcr.com',  '204440444', '1990-02-17', N'Alajuela, Grecia',          N'Casado/a',    N'Técnico',                    950000),
    ('tomas.diaz@radifaxcr.com',       '405550555', '1995-09-30', N'San José, Desamparados',    N'Soltero/a',   N'Diplomado',                  900000),
    ('kimberly.sanchez@radifaxcr.com', '506660666', '1993-06-14', N'Heredia, Santo Domingo',    N'Unión libre', N'Licenciatura',              1100000),
    ('henry.ortiz@radifaxcr.com',      '607770777', '1988-12-01', N'Puntarenas, Esparza',       N'Divorciado/a',N'Bachillerato universitario',1050000);

UPDATE u
SET Cedula          = COALESCE(u.Cedula, d.Cedula),
    FechaNacimiento = COALESCE(u.FechaNacimiento, d.FechaNacimiento),
    Direccion       = COALESCE(u.Direccion, d.Direccion),
    EstadoCivil     = COALESCE(u.EstadoCivil, d.EstadoCivil),
    GradoAcademico  = COALESCE(u.GradoAcademico, d.GradoAcademico),
    Salario         = COALESCE(u.Salario, d.Salario),
    FechaCreacion   = COALESCE(u.FechaCreacion, SYSUTCDATETIME())
FROM Usuario u
INNER JOIN @DatosCuentas d ON d.Correo = u.Correo;


-- 7) Inventario: catalogo base y equipos de ejemplo (solo se insertan si no existen)
INSERT INTO CategoriaEquipo (Nombre, ManejaCantidad)
SELECT v.Nombre, v.ManejaCantidad
FROM (VALUES
    (N'Radio portátil', 0), (N'Radio móvil', 0), (N'Repetidora', 0),
    (N'Accesorio', 1), (N'Repuesto', 1), (N'Batería', 1)
) AS v(Nombre, ManejaCantidad)
WHERE NOT EXISTS (SELECT 1 FROM CategoriaEquipo c WHERE c.Nombre = v.Nombre);

INSERT INTO Proveedor (Nombre, Contacto, Correo, Telefono)
SELECT v.Nombre, v.Contacto, v.Correo, v.Telefono
FROM (VALUES
    (N'Motorola Solutions Costa Rica', N'Laura Jiménez', 'ventas@motorola-cr.example', '22001000'),
    (N'Kenwood Latinoamérica', N'Pablo Rojas', 'pedidos@kenwood-la.example', '22002000'),
    (N'Hytera Comunicaciones', N'Marta Solís', 'cuentas@hytera-cr.example', '22003000'),
    (N'Distribuidora Tecnológica CR', N'Andrés Mora', 'contacto@distec.example', '22004000')
) AS v(Nombre, Contacto, Correo, Telefono)
WHERE NOT EXISTS (SELECT 1 FROM Proveedor p WHERE p.Nombre = v.Nombre);

INSERT INTO ModeloEquipo (IdCategoria, Marca, Modelo, DescripcionTecnica)
SELECT c.IdCategoria, v.Marca, v.Modelo, v.Descripcion
FROM (VALUES
    (N'Radio portátil', 'Motorola', 'CP200', N'Radio portátil VHF/UHF, 16 canales, 4 W'),
    (N'Radio portátil', 'Kenwood', 'TK-3170', N'Radio portátil UHF, 16 canales, 5 W'),
    (N'Radio portátil', 'Kenwood', 'TK-3401', N'Radio portátil UHF, 16 canales, 4 W, resistente al agua'),
    (N'Radio móvil', 'Motorola', 'DGM4100', N'Radio móvil digital VHF, 25 W'),
    (N'Repetidora', 'Motorola', 'SLR 1000', N'Repetidora UHF de 40 W, duplexor integrado'),
    (N'Batería', 'Kenwood', 'KNB-45', N'Batería Li-Ion 1550 mAh para serie TK-3000'),
    (N'Accesorio', 'Motorola', 'Antena UHF', N'Antena helicoidal UHF 450-470 MHz')
) AS v(Categoria, Marca, Modelo, Descripcion)
INNER JOIN CategoriaEquipo c ON c.Nombre = v.Categoria
WHERE NOT EXISTS (SELECT 1 FROM ModeloEquipo m WHERE m.IdCategoria = c.IdCategoria AND m.Marca = v.Marca AND m.Modelo = v.Modelo);

INSERT INTO StockMinimoCategoria (IdCategoria, CantidadMinima)
SELECT c.IdCategoria, v.Minimo
FROM (VALUES (N'Radio portátil', 5), (N'Batería', 10), (N'Repetidora', 1)) AS v(Categoria, Minimo)
INNER JOIN CategoriaEquipo c ON c.Nombre = v.Categoria
WHERE NOT EXISTS (SELECT 1 FROM StockMinimoCategoria s WHERE s.IdCategoria = c.IdCategoria);

IF NOT EXISTS (SELECT 1 FROM Equipo)
BEGIN
    DECLARE @IdAdminInv INT = (SELECT TOP 1 IdUsuario FROM Usuario WHERE Correo = 'admin@radifaxcr.com');

    INSERT INTO Equipo (IdModelo, IdProveedor, NumeroSerie, Estado, Propietario, Ubicacion, FechaAdquisicion, CostoCompra, Cantidad)
    SELECT m.IdModelo, p.IdProveedor, v.Serie, v.Estado, v.Propietario, v.Ubicacion, v.Fecha, v.Costo, v.Cantidad
    FROM (VALUES
        ('SN-88213', 'Motorola', 'CP200',   N'Motorola Solutions Costa Rica', 'Disponible',        'Radifax', N'Bodega San José', '2025-02-10', 185000, 1),
        ('SN-88214', 'Kenwood',  'TK-3170', N'Kenwood Latinoamérica',        'Alquilado',         'Radifax', N'Hotel Los Sueños', '2025-03-04', 142000, 1),
        ('SN-88215', 'Kenwood',  'TK-3170', N'Kenwood Latinoamérica',        'Disponible',        'Radifax', N'Bodega San José', '2025-03-04', 142000, 1),
        ('SN-88216', 'Kenwood',  'TK-3170', N'Kenwood Latinoamérica',        'Disponible',        'Radifax', N'Bodega San José', '2025-03-04', 142000, 1),
        ('SN-90011', 'Motorola', 'CP200',   N'Motorola Solutions Costa Rica', 'En mantenimiento', 'Radifax', N'Taller Radifax', '2024-11-18', 185000, 1),
        ('SN-90032', 'Kenwood',  'TK-3401', N'Kenwood Latinoamérica',        'Alquilado',         'Radifax', N'Autobuses San José', '2025-06-20', 158000, 1),
        ('SN-90033', 'Kenwood',  'TK-3401', N'Kenwood Latinoamérica',        N'En garantía',      'Radifax', N'Taller Radifax', '2025-06-20', 158000, 1),
        ('SN-70101', 'Motorola', 'DGM4100', N'Motorola Solutions Costa Rica', 'Disponible',        'Radifax', N'Bodega San José', '2025-01-15', 320000, 1),
        ('SN-77002', 'Motorola', 'SLR 1000', N'Motorola Solutions Costa Rica', N'En reparación',  'Radifax', N'Taller Radifax', '2024-08-09', 1450000, 1),
        ('SN-77003', 'Motorola', 'SLR 1000', N'Motorola Solutions Costa Rica', 'Alquilado',       N'Cliente', N'Cerro Buena Vista', '2025-09-01', 1450000, 1),
        ('SN-60001', 'Motorola', 'CP200',   N'Motorola Solutions Costa Rica', 'Dado de baja',     'Radifax', N'Bodega San José', '2022-05-02', 120000, 1),
        ('LT-KNB45-01', 'Kenwood', 'KNB-45', N'Distribuidora Tecnológica CR', 'Disponible',       'Radifax', N'Bodega San José', '2026-01-12', 18000, 24),
        ('LT-ANT-01',   'Motorola', 'Antena UHF', N'Distribuidora Tecnológica CR', 'Disponible',  'Radifax', N'Bodega San José', '2026-01-12', 6500, 15)
    ) AS v(Serie, Marca, Modelo, Proveedor, Estado, Propietario, Ubicacion, Fecha, Costo, Cantidad)
    INNER JOIN ModeloEquipo m ON m.Marca = v.Marca AND m.Modelo = v.Modelo
    INNER JOIN Proveedor p ON p.Nombre = v.Proveedor;

    UPDATE Equipo SET FechaBaja = '2026-03-15', MotivoBaja = N'Daño irreparable en la placa principal' WHERE NumeroSerie = 'SN-60001';

    INSERT INTO MovimientoInventario (IdEquipo, IdUsuario, TipoMovimiento, EstadoAnterior, EstadoNuevo, Fecha, Observacion, Cantidad)
    SELECT e.IdEquipo, @IdAdminInv, 'Compra', NULL, 'Disponible', DATEADD(HOUR, 8, CAST(e.FechaAdquisicion AS DATETIME)),
           N'Alta del equipo en el inventario', e.Cantidad
    FROM Equipo e;

    INSERT INTO BitacoraEquipo (IdEquipo, Fecha, Descripcion)
    SELECT e.IdEquipo, DATEADD(HOUR, 8, CAST(e.FechaAdquisicion AS DATETIME)), N'Equipo registrado en el inventario con estado Disponible.'
    FROM Equipo e;

    INSERT INTO MovimientoInventario (IdEquipo, IdUsuario, TipoMovimiento, EstadoAnterior, EstadoNuevo, Fecha, Observacion)
    SELECT e.IdEquipo, @IdAdminInv, N'Cambio de estado', 'Disponible', e.Estado, DATEADD(DAY, 20, CAST(e.FechaAdquisicion AS DATETIME)), N'Cambio de estado registrado en el inventario'
    FROM Equipo e
    WHERE e.Estado <> 'Disponible';
END

INSERT INTO AccesorioModelo (IdModelo, Nombre, Cantidad)
SELECT m.IdModelo, v.Nombre, v.Cantidad
FROM (VALUES
    ('Motorola', 'CP200',   N'Cargador de escritorio', 12),
    ('Motorola', 'CP200',   N'Clip de cinturón', 30),
    ('Kenwood',  'TK-3170', N'Cargador de escritorio', 8),
    ('Kenwood',  'TK-3170', N'Audífono con micrófono', 20),
    ('Kenwood',  'TK-3401', N'Antena UHF', 10)
) AS v(Marca, Modelo, Nombre, Cantidad)
INNER JOIN ModeloEquipo m ON m.Marca = v.Marca AND m.Modelo = v.Modelo
WHERE NOT EXISTS (SELECT 1 FROM AccesorioModelo a WHERE a.IdModelo = m.IdModelo AND a.Nombre = v.Nombre);

INSERT INTO Repuesto (IdModelo, Nombre, Cantidad)
SELECT m.IdModelo, v.Nombre, v.Cantidad
FROM (VALUES
    ('Motorola', 'CP200',   N'Pantalla LCD', 6),
    ('Motorola', 'CP200',   N'Botón PTT', 14),
    ('Kenwood',  'TK-3170', N'Placa principal', 3),
    ('Motorola', 'SLR 1000', N'Fuente de poder', 2)
) AS v(Marca, Modelo, Nombre, Cantidad)
INNER JOIN ModeloEquipo m ON m.Marca = v.Marca AND m.Modelo = v.Modelo
WHERE NOT EXISTS (SELECT 1 FROM Repuesto r WHERE r.IdModelo = m.IdModelo AND r.Nombre = v.Nombre);


-- 8) Alquiler: clientes, contratos y contactos de ejemplo (solo si aun no hay contratos)
INSERT INTO Cliente (Empresa, Contacto, Correo, Telefono)
SELECT v.Empresa, v.Contacto, v.Correo, v.Telefono
FROM (VALUES
    (N'Hotel Los Sueños', N'Carolina Vega', 'compras@lossuenos.example', '26300000'),
    (N'Autobuses San José', N'Mario Quesada', 'flota@autobusessj.example', '22550000'),
    (N'Bomberos de Costa Rica', N'Cap. Luis Araya', 'logistica@bomberos.example', '22200000'),
    (N'Marina Pez Vela', N'Daniela Ruiz', 'operaciones@pezvela.example', '27770000')
) AS v(Empresa, Contacto, Correo, Telefono)
WHERE NOT EXISTS (SELECT 1 FROM Cliente c WHERE c.Empresa = v.Empresa);

IF NOT EXISTS (SELECT 1 FROM Contrato)
BEGIN
    DECLARE @IdVendedorCt INT = (SELECT TOP 1 IdUsuario FROM Usuario WHERE Correo = 'kimberly.sanchez@radifaxcr.com');

    INSERT INTO Contrato (IdCliente, Estado, FechaInicio, FechaVencimiento, MontoMensual, Condiciones, IdVendedor)
    SELECT c.IdCliente, 'Activo', v.Inicio, v.Vence, v.Monto, v.Condiciones, @IdVendedorCt
    FROM (VALUES
        (N'Hotel Los Sueños', '2025-11-02', '2026-11-02', 85000, N'Alquiler anual de radios para el personal del hotel. Incluye mantenimiento preventivo.'),
        (N'Autobuses San José', '2026-02-01', '2027-02-01', 120000, N'Radios móviles para la flota. Cambio de baterías incluido.'),
        (N'Bomberos de Costa Rica', '2026-05-15', '2027-05-15', 310000, N'Repetidora instalada en sitio propiedad del cliente.')
    ) AS v(Empresa, Inicio, Vence, Monto, Condiciones)
    INNER JOIN Cliente c ON c.Empresa = v.Empresa;

    INSERT INTO ContratoEquipo (IdContrato, IdEquipo, FechaAsignacion)
    SELECT ct.IdContrato, e.IdEquipo, ct.FechaInicio
    FROM (VALUES (N'Hotel Los Sueños', 'SN-88214'), (N'Autobuses San José', 'SN-90032'), (N'Bomberos de Costa Rica', 'SN-77003')) AS v(Empresa, Serie)
    INNER JOIN Cliente c ON c.Empresa = v.Empresa
    INNER JOIN Contrato ct ON ct.IdCliente = c.IdCliente
    INNER JOIN Equipo e ON e.NumeroSerie = v.Serie;

    INSERT INTO ContactoInicial (Empresa, Contacto, MedioContacto, DatoContacto, Motivo, IdVendedor, Estado, FechaRegistro, IdUsuarioRegistra)
    SELECT v.Empresa, v.Contacto, v.Medio, v.Dato, v.Motivo, @IdVendedorCt, 'Asignado', DATEADD(DAY, v.Dias, GETDATE()), (SELECT TOP 1 IdUsuario FROM Usuario WHERE Correo = 'admin@radifaxcr.com')
    FROM (VALUES
        (N'Marina Pez Vela', N'Daniela Ruiz', N'Teléfono', '27770000', N'Consulta por alquiler de 6 radios para temporada alta', -3),
        (N'Refinadora Costarricense', N'Jorge Salas', 'Correo', 'jsalas@refinadora.example', N'Cotización de repetidora para planta', -1)
    ) AS v(Empresa, Contacto, Medio, Dato, Motivo, Dias);

    INSERT INTO ContactoHistorial (IdContacto, IdUsuario, IdVendedorAnterior, IdVendedorNuevo, Motivo)
    SELECT IdContacto, IdUsuarioRegistra, NULL, @IdVendedorCt, N'Asignación inicial' FROM ContactoInicial;
END


-- 9) Alquiler (semana 2): bitacora de los contratos de ejemplo y cambios de bateria
INSERT INTO Auditoria (IdUsuario, Modulo, Entidad, IdEntidad, Accion, Fecha, Detalle)
SELECT ct.IdVendedor, 'Alquiler', 'Contrato', ct.IdContrato, 'CONTRATO_REGISTRADO', CAST(ct.FechaInicio AS DATETIME),
       cl.Empresa + N': contrato de ejemplo registrado'
FROM Contrato ct
INNER JOIN Cliente cl ON cl.IdCliente = ct.IdCliente
WHERE NOT EXISTS (SELECT 1 FROM Auditoria a WHERE a.Modulo = 'Alquiler' AND a.Entidad = 'Contrato' AND a.IdEntidad = ct.IdContrato AND a.Accion = 'CONTRATO_REGISTRADO');

IF NOT EXISTS (SELECT 1 FROM CambioBateria)
BEGIN
    INSERT INTO CambioBateria (IdRadio, IdBateriaNueva, NumeroSerieBateria, IdUsuario, FechaCambio)
    SELECT e.IdEquipo, NULL, v.Bateria, (SELECT TOP 1 IdUsuario FROM Usuario WHERE Correo = 'ricardo.infante@radifaxcr.com'), v.Fecha
    FROM (VALUES ('SN-88214', 'KNB45-0007', '2025-11-03'), ('SN-88214', 'KNB45-0001', '2024-10-20')) AS v(Serie, Bateria, Fecha)
    INNER JOIN Equipo e ON e.NumeroSerie = v.Serie;
END


-- 10) Accesorios entregados en los contratos de ejemplo
IF NOT EXISTS (SELECT 1 FROM ContratoAccesorio)
BEGIN
    INSERT INTO ContratoAccesorio (IdContrato, IdAccesorioModelo, Cantidad)
    SELECT ct.IdContrato, a.IdAccesorioModelo, v.Cantidad
    FROM (VALUES (N'Hotel Los Sueños', N'Cargador de escritorio', 1), (N'Hotel Los Sueños', N'Audífono con micrófono', 2)) AS v(Empresa, Accesorio, Cantidad)
    INNER JOIN Cliente cl ON cl.Empresa = v.Empresa
    INNER JOIN Contrato ct ON ct.IdCliente = cl.IdCliente
    INNER JOIN AccesorioModelo a ON a.Nombre = v.Accesorio
    INNER JOIN ModeloEquipo m ON m.IdModelo = a.IdModelo AND m.Modelo = 'TK-3170';
END

-- GTST: recepción y parámetros iniciales, sin modificar permisos personalizados existentes.
IF NOT EXISTS (SELECT 1 FROM Rol WHERE Nombre=N'Recepcionista')
    INSERT Rol(Nombre,Descripcion,Activo) VALUES(N'Recepcionista',N'Registra ingresos al taller y consulta comprobantes e historiales de servicio.',1);
INSERT RolPermiso(IdRol,IdPermiso,Lectura,Escritura,Edicion,Eliminacion)
SELECT r.IdRol,p.IdPermiso,1,1,1,0 FROM Rol r CROSS JOIN Permiso p
WHERE r.Nombre=N'Recepcionista' AND p.IdModulo=2
AND NOT EXISTS(SELECT 1 FROM RolPermiso rp WHERE rp.IdRol=r.IdRol AND rp.IdPermiso=p.IdPermiso);
IF NOT EXISTS(SELECT 1 FROM ConfiguracionTickets WHERE Id=1)
    INSERT ConfiguracionTickets(Id,CargaMaxima,DiasHabilesEstimados) VALUES(1,5,5);

-- 11) Requisitos técnicos previos a la instalación de una repetidora (checklist, CARR-011)
INSERT INTO RequisitoInstalacion (Nombre, Orden)
SELECT v.Nombre, v.Orden
FROM (VALUES
    (N'Sitio de instalación accesible y autorizado por el cliente', 1),
    (N'Energía eléctrica disponible y estable en el sitio', 2),
    (N'Torre o mástil en condiciones de soportar la antena', 3),
    (N'Sistema de puesta a tierra y protección contra descargas', 4),
    (N'Antena y línea de transmisión (cable coaxial) verificadas', 5),
    (N'Duplexor y accesorios completos según la ficha técnica', 6),
    (N'Frecuencias de transmisión y recepción autorizadas', 7),
    (N'Equipo probado en taller antes de salir al sitio', 8)
) AS v(Nombre, Orden)
WHERE NOT EXISTS (SELECT 1 FROM RequisitoInstalacion r WHERE r.Nombre = v.Nombre);


-- 12) Permisos de Inventario y Alquiler según las historias de usuario (solo agrega los que faltan)
--   Vendedor: consulta el inventario (INVE-002, 006, 010) y gestiona contratos (CARR-002, 003, 014).
--   Recepcionista: registra los contactos iniciales (CARR-001).
DECLARE @PermisosInvAlq TABLE (RolNombre VARCHAR(100), IdModulo INT, Lectura BIT, Escritura BIT, Edicion BIT, Eliminacion BIT);
INSERT INTO @PermisosInvAlq VALUES
    (N'Vendedor / Ejecutivo de cuenta', 3, 1, 1, 1, 0),
    (N'Vendedor / Ejecutivo de cuenta', 4, 1, 0, 0, 0),
    (N'Recepcionista', 3, 1, 1, 0, 0);

INSERT INTO RolPermiso (IdRol, IdPermiso, Lectura, Escritura, Edicion, Eliminacion)
SELECT r.IdRol, p.IdPermiso, s.Lectura, s.Escritura, s.Edicion, s.Eliminacion
FROM @PermisosInvAlq s
INNER JOIN Rol r ON r.Nombre COLLATE Latin1_General_CI_AI = s.RolNombre
INNER JOIN Permiso p ON p.IdModulo = s.IdModulo
WHERE NOT EXISTS (SELECT 1 FROM RolPermiso rp WHERE rp.IdRol = r.IdRol AND rp.IdPermiso = p.IdPermiso);

-- Corrige el permiso heredado del Técnico en Inventario (solo si todavía está como solo lectura, el valor viejo por omisión):
-- las historias INVE-001 y INVE-003 piden que el técnico registre equipos y cambie su estado.
UPDATE rp
SET Escritura = 1, Edicion = 1
FROM RolPermiso rp
INNER JOIN Rol r ON r.IdRol = rp.IdRol
INNER JOIN Permiso p ON p.IdPermiso = rp.IdPermiso
WHERE r.Nombre COLLATE Latin1_General_CI_AI = N'Técnico' AND p.IdModulo = 4
  AND rp.Lectura = 1 AND rp.Escritura = 0 AND rp.Edicion = 0 AND rp.Eliminacion = 0;

-- Cuenta de prueba para la recepción (CARR-001). Usa la misma contraseña que la de Kimberly Sánchez: Ventas#2026
INSERT INTO Usuario (IdRol, Nombre, Correo, PasswordHash, Activo, IntentosFallidos)
SELECT r.IdRol, N'Laura Recepción', 'recepcion@radifaxcr.com', v.PasswordHash, 1, 0
FROM Rol r
CROSS APPLY (SELECT TOP 1 PasswordHash FROM Usuario WHERE Correo = 'kimberly.sanchez@radifaxcr.com') v
WHERE r.Nombre COLLATE Latin1_General_CI_AI = N'Recepcionista'
  AND NOT EXISTS (SELECT 1 FROM Usuario ex WHERE ex.Correo = 'recepcion@radifaxcr.com');

-- Segundo técnico y segundo vendedor para las demostraciones: la asignación entre dos técnicos y la asignación en cascada de
-- vendedores (Henry Ortiz queda inactivo; al reactivarlo entra en la rotación). Usan las contraseñas de Ricardo (RadifaxCR2026)
-- y de Kimberly (Ventas#2026).
INSERT INTO Usuario (IdRol, Nombre, Correo, PasswordHash, Activo, IntentosFallidos)
SELECT r.IdRol, N'Tomás Díaz', 'tomas.diaz@radifaxcr.com', c.PasswordHash, 1, 0
FROM Rol r
CROSS APPLY (SELECT TOP 1 PasswordHash FROM Usuario WHERE Correo = 'ricardo.infante@radifaxcr.com') c
WHERE r.Nombre COLLATE Latin1_General_CI_AI = N'Técnico'
  AND NOT EXISTS (SELECT 1 FROM Usuario ex WHERE ex.Correo = 'tomas.diaz@radifaxcr.com');

INSERT INTO Usuario (IdRol, Nombre, Correo, PasswordHash, Activo, IntentosFallidos)
SELECT r.IdRol, N'Henry Ortiz', 'henry.ortiz@radifaxcr.com', c.PasswordHash, 0, 0
FROM Rol r
CROSS APPLY (SELECT TOP 1 PasswordHash FROM Usuario WHERE Correo = 'kimberly.sanchez@radifaxcr.com') c
WHERE r.Nombre COLLATE Latin1_General_CI_AI = N'Vendedor / Ejecutivo de cuenta'
  AND NOT EXISTS (SELECT 1 FROM Usuario ex WHERE ex.Correo = 'henry.ortiz@radifaxcr.com');

IF NOT EXISTS (SELECT 1 FROM dbo.ConfiguracionGiras WHERE Id=1)
    INSERT dbo.ConfiguracionGiras (Id, MinutosJornada) VALUES (1, 480);

-- Si Tomás ya existía con una contraseña de relleno que no permite iniciar sesión, se le asigna la de Ricardo.
UPDATE t SET t.PasswordHash = r.PasswordHash, t.IntentosFallidos = 0
FROM Usuario t
CROSS APPLY (SELECT TOP 1 PasswordHash FROM Usuario WHERE Correo = 'ricardo.infante@radifaxcr.com') r
WHERE t.Correo = 'tomas.diaz@radifaxcr.com' AND t.PasswordHash LIKE '$2a$11$PLACE%';

-- AIA-008: reglas iniciales del agente de IA. Los valores son PROVISIONALES: el cliente aún no definió los umbrales ni los períodos
-- y el administrador puede cambiarlos desde la configuración (cada cambio crea una versión nueva). Solo se insertan si no existen,
-- así un cambio hecho por el administrador no se pisa en cada despliegue.
INSERT INTO AiaRegla (Codigo, IdHistoria, Nombre, Descripcion, Condicion, Accion, ResponsableEscalamiento, ParametrosJson)
SELECT v.Codigo, v.IdHistoria, v.Nombre, v.Descripcion, v.Condicion, v.Accion, v.Responsable, v.Parametros
FROM (VALUES
    ('FALLAS_REPETIDAS_SERIE', 'AIA-005', N'Fallas repetidas por equipo',
     N'Detecta equipos con varias fallas dentro de un período para avisar a quien decide continuar el servicio, dar de baja o pedir una revisión especial.',
     N'Un mismo número de serie acumula al menos el umbral de fallas dentro del período de análisis.',
     N'Crear un aviso para el responsable con el detalle de las fallas.', N'Coordinador técnico',
     N'{"umbralFallas":3,"periodoAnalisisDias":90}'),
    ('CLIENTE_ANOMALIAS', 'AIA-007', N'Cliente con muchos reportes',
     N'Detecta clientes con una cantidad inusual de reportes en un período para avisar a su vendedor o ejecutivo de cuenta.',
     N'El cliente acumula al menos el umbral de reportes dentro del período de análisis.',
     N'Crear un aviso para el responsable con los reportes involucrados.', N'Vendedor / Ejecutivo de cuenta',
     N'{"umbralTickets":4,"periodoAnalisisDias":30}'),
    ('CLASIFICACION_TICKET', 'AIA-003', N'Clasificación sugerida de reportes',
     N'Define desde qué confianza el agente propone una clasificación o una asignación; por debajo de ese nivel la sugerencia se marca para revisión.',
     N'La confianza de la sugerencia es menor al umbral.',
     N'Marcar la sugerencia para revisión del administrador.', N'Coordinador técnico',
     N'{"umbralConfianza":70}'),
    ('ASISTENTE_GENERAL', 'AIA-001', N'Asistente de consultas',
     N'Define desde qué confianza las respuestas del asistente se consideran seguras; las de menor confianza quedan para revisión del administrador (AIA-009).',
     N'La confianza de la respuesta es menor al umbral.',
     N'Marcar la respuesta para revisión del administrador.', N'Administrador del sistema',
     N'{"umbralConfianza":70}')
) AS v(Codigo, IdHistoria, Nombre, Descripcion, Condicion, Accion, Responsable, Parametros)
WHERE NOT EXISTS (SELECT 1 FROM AiaRegla ex WHERE ex.Codigo = v.Codigo);

-- Versión 1 de cada regla (el historial de AIA-008 empieza con los valores iniciales).
INSERT INTO AiaReglaVersion (IdRegla, Version, Condicion, Accion, ResponsableEscalamiento, ParametrosJson, Activa, Observacion)
SELECT r.IdRegla, r.Version, r.Condicion, r.Accion, r.ResponsableEscalamiento, r.ParametrosJson, r.Activa, N'Valores iniciales (provisionales)'
FROM AiaRegla r
WHERE r.Codigo IN ('FALLAS_REPETIDAS_SERIE', 'CLIENTE_ANOMALIAS', 'CLASIFICACION_TICKET', 'ASISTENTE_GENERAL')
  AND NOT EXISTS (SELECT 1 FROM AiaReglaVersion ex WHERE ex.IdRegla = r.IdRegla AND ex.Version = r.Version);

-- AIA-006: regla de prioridad de alertas (valores PROVISIONALES: el cliente aún no definió los puntajes ni el desempate; el
-- administrador los cambia desde la configuración). Puntaje = 30 por cada nivel de urgencia + 1 por cada día de atraso (hasta 30 días);
-- Crítica desde 100, Alta desde 70, Media desde 40 y Baja por debajo.
INSERT INTO AiaRegla (Codigo, IdHistoria, Nombre, Descripcion, Condicion, Accion, ResponsableEscalamiento, ParametrosJson)
SELECT 'PRIORIDAD_ALERTAS', 'AIA-006', N'Prioridad de alertas',
       N'Calcula qué tan urgente es cada alerta para ordenarlas de la más a la menos prioritaria.',
       N'Cada alerta suma puntos por su urgencia y por los días de atraso (con un tope).',
       N'Asignar prioridad Crítica, Alta, Media o Baja y ordenar las alertas.', N'Administrador del sistema',
       N'{"pesoUrgencia":30,"pesoDiaAtraso":1,"topeDiasAtraso":30,"umbralCritica":100,"umbralAlta":70,"umbralMedia":40}'
WHERE NOT EXISTS (SELECT 1 FROM AiaRegla ex WHERE ex.Codigo = 'PRIORIDAD_ALERTAS');

INSERT INTO AiaReglaVersion (IdRegla, Version, Condicion, Accion, ResponsableEscalamiento, ParametrosJson, Activa, Observacion)
SELECT r.IdRegla, r.Version, r.Condicion, r.Accion, r.ResponsableEscalamiento, r.ParametrosJson, r.Activa, N'Valores iniciales (provisionales)'
FROM AiaRegla r
WHERE r.Codigo = 'PRIORIDAD_ALERTAS'
  AND NOT EXISTS (SELECT 1 FROM AiaReglaVersion ex WHERE ex.IdRegla = r.IdRegla AND ex.Version = r.Version);
