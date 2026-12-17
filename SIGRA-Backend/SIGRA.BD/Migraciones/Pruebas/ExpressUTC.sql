-- Ejecutar únicamente en una base desechable con datos iniciales.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() NOT LIKE 'SIGRA[_]ExpressQA[_]%' THROW 51000,'Use una base SIGRA_ExpressQA_*',1;
BEGIN TRANSACTION;
DECLARE @Cliente INT=(SELECT MIN(IdCliente) FROM Cliente WHERE Activo=1),
        @Tecnico INT=(SELECT MIN(IdUsuario) FROM Usuario u JOIN Rol r ON r.IdRol=u.IdRol
                      WHERE r.Nombre COLLATE Latin1_General_CI_AI='Tecnico' AND u.Activo=1),
        @Usuario INT=(SELECT MIN(IdUsuario) FROM Usuario WHERE Activo=1),
        @Antes DATETIME=GETUTCDATE();
EXEC dbo.sp_Gira_CrearExpress @Cliente,@Tecnico,N'Prueba UTC',@Usuario;
IF NOT EXISTS (SELECT 1 FROM Gira WHERE Tipo='Express' AND MotivoExpress=N'Prueba UTC'
               AND FechaInicio BETWEEN @Antes AND GETUTCDATE())
    THROW 51000,'La Express no se almacenó en UTC',1;
DECLARE @Casos TABLE (Nombre VARCHAR(50),Tipo VARCHAR(20),Inicio DATETIME,Esperada DATETIME);
INSERT @Casos VALUES
('QA tarde','Express','20261212 23:53','20261212 17:53'),
('QA tarde 2','Express','20261207 22:28','20261207 16:28'),
('QA cambio de día','Express','20261213 02:00','20261212 20:00'),
('QA programada','Programada','20261213 02:00','20261213 02:00'),
('QA instalación','Instalacion','20261213 02:00','20261213 02:00');
INSERT Gira(Nombre,Tipo,FechaInicio) SELECT Nombre,Tipo,Inicio FROM @Casos;
IF EXISTS (SELECT 1 FROM @Casos c JOIN Gira g ON g.Nombre=c.Nombre WHERE g.FechaInicioCR<>c.Esperada)
    THROW 51000,'La agenda no respeta el día y la hora de Costa Rica',1;
ROLLBACK;
PRINT 'OK: almacenamiento UTC, agenda CR y giras ordinarias';
