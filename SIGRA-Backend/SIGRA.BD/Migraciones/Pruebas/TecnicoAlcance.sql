-- Solo en una base de pruebas con datos iniciales. La transacción revierte los registros.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
IF DB_NAME() NOT LIKE 'SIGRA[_]TecnicoQA[_]%' THROW 51000, 'Use una base SIGRA_TecnicoQA_*', 1;
BEGIN TRANSACTION;
DECLARE @Cliente INT=(SELECT MIN(IdCliente) FROM Cliente WHERE Activo=1),
        @Tecnico INT, @Otro INT, @Gira INT, @Parada INT, @Contrato INT, @Ajeno INT,
        @A INT=(SELECT MIN(IdEquipo) FROM Equipo), @B INT=(SELECT MAX(IdEquipo) FROM Equipo);
SELECT @Tecnico=MIN(IdUsuario), @Otro=MAX(IdUsuario) FROM Usuario u JOIN Rol r ON r.IdRol=u.IdRol
WHERE r.Nombre COLLATE Latin1_General_CI_AI='Tecnico' AND u.Activo=1;
IF @Tecnico IS NULL OR @Tecnico=@Otro OR @A IS NULL OR @A=@B OR @Cliente IS NULL THROW 51000,'Faltan datos iniciales',1;
INSERT Contrato(IdCliente,FechaInicio,FechaVencimiento,MontoMensual)
VALUES(@Cliente,DATEADD(DAY,-1,dbo.fn_HoyCR()),DATEADD(YEAR,1,dbo.fn_HoyCR()),500);
SET @Contrato=SCOPE_IDENTITY();
INSERT Contrato(IdCliente,FechaInicio,FechaVencimiento,MontoMensual)
VALUES(@Cliente,DATEADD(DAY,-1,dbo.fn_HoyCR()),DATEADD(YEAR,1,dbo.fn_HoyCR()),900);
SET @Ajeno=SCOPE_IDENTITY();
INSERT ContratoEquipo(IdContrato,IdEquipo) VALUES(@Contrato,@A),(@Contrato,@B),(@Ajeno,@B);
INSERT Gira(Nombre,FechaInicio) VALUES('Visita técnica',GETDATE());
SET @Gira=SCOPE_IDENTITY();
INSERT GiraTecnico(IdGira,IdUsuario) VALUES(@Gira,@Tecnico),(@Gira,@Otro);
INSERT GiraCliente(IdGira,IdCliente,IdTecnicoResponsable) VALUES(@Gira,@Cliente,@Tecnico);
SET @Parada=SCOPE_IDENTITY();
INSERT GiraClienteEquipo(IdGiraCliente,IdEquipo,Origen) VALUES(@Parada,@A,'Contrato');
DECLARE @Filas TABLE (IdContrato INT,Codigo VARCHAR(20),Empresa NVARCHAR(150),Estado NVARCHAR(30),Vigente BIT,
    Inicio DATE,Fin DATE,Cubre BIT,Contacto NVARCHAR(150),Telefono VARCHAR(20),Direccion NVARCHAR(MAX),
    IdEquipo INT,NumeroSerie VARCHAR(50),Marca NVARCHAR(150),Modelo NVARCHAR(150),Categoria NVARCHAR(150),
    EstadoEquipo VARCHAR(30),FechaAsignacion DATE);
INSERT @Filas EXEC dbo.sp_Contrato_Listar @IdTecnico=@Tecnico;
IF (SELECT COUNT(*) FROM @Filas WHERE IdContrato IN (@Contrato,@Ajeno))<>1
   OR NOT EXISTS(SELECT 1 FROM @Filas WHERE IdContrato=@Contrato AND IdEquipo=@A)
    THROW 51000, 'La parada dio acceso a otro equipo o contrato', 1;
DELETE @Filas;
INSERT @Filas EXEC dbo.sp_Contrato_Listar @IdTecnico=@Otro;
IF EXISTS(SELECT 1 FROM @Filas WHERE IdContrato IN (@Contrato,@Ajeno)) THROW 51000,'Otro técnico vio la parada',1;
INSERT Ticket(IdCliente,CodigoSeguimiento,TipoServicio,Estado,DescripcionProblema)
VALUES(@Cliente,REPLACE(CONVERT(VARCHAR(36),NEWID()),'-',''),'Mantenimiento preventivo','Asignada','Verificar equipo');
DECLARE @Ticket INT=SCOPE_IDENTITY();
INSERT TicketGestion(IdTicket,NumeroBoleta,Solicitud,Empresa,Contacto,Telefono,IdUsuarioRegistro,IdTecnicoAsignado)
VALUES(@Ticket,987654321,NEWID(),'Empresa QA','Contacto QA','22222222',@Otro,@Otro);
INSERT TicketEquipo(IdTicket,IdEquipo,IdContrato) VALUES(@Ticket,@B,@Contrato);
DELETE @Filas;
INSERT @Filas EXEC dbo.sp_Contrato_Listar @IdTecnico=@Otro;
IF (SELECT COUNT(*) FROM @Filas WHERE IdContrato IN (@Contrato,@Ajeno))<>1
   OR NOT EXISTS(SELECT 1 FROM @Filas WHERE IdContrato=@Contrato AND IdEquipo=@B)
    THROW 51000,'La boleta debe habilitar solo su equipo y contrato',1;
DELETE @Filas;
INSERT @Filas EXEC dbo.sp_Contrato_Listar @IdTecnico=@Tecnico;
IF EXISTS(SELECT 1 FROM @Filas WHERE IdContrato IN (@Contrato,@Ajeno) AND IdEquipo=@B)
    THROW 51000,'Una boleta de otro técnico amplió la parada',1;
DECLARE @SerieAjena VARCHAR(150)=(SELECT NumeroSerie FROM Equipo WHERE IdEquipo=@B);
DELETE @Filas;
INSERT @Filas EXEC dbo.sp_Contrato_Listar @IdTecnico=@Tecnico,@Texto=@SerieAjena;
IF EXISTS(SELECT 1 FROM @Filas WHERE IdContrato IN (@Contrato,@Ajeno))
    THROW 51000,'El filtro encontró una serie ajena',1;
UPDATE Gira SET Estado='Cerrada' WHERE IdGira=@Gira;
DELETE @Filas;
INSERT @Filas EXEC dbo.sp_Contrato_Listar @IdTecnico=@Tecnico;
IF EXISTS(SELECT 1 FROM @Filas WHERE IdContrato IN (@Contrato,@Ajeno)) THROW 51000,'Quedó acceso histórico',1;
UPDATE Ticket SET Estado='Cerrada' WHERE IdTicket=@Ticket;
DELETE @Filas;
INSERT @Filas EXEC dbo.sp_Contrato_Listar @IdTecnico=@Otro;
IF EXISTS(SELECT 1 FROM @Filas WHERE IdContrato IN (@Contrato,@Ajeno)) THROW 51000,'Quedó acceso tras cerrar boleta',1;
ROLLBACK;
PRINT 'OK: acceso por equipo, parada, boleta y cierre';
