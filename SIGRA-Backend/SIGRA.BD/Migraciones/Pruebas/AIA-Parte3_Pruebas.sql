/*
  PRUEBA AIA (partes 2 y 3) - NO es una migración. Crea datos de ejemplo, ejecuta la detección, las decisiones, la revisión del
  administrador y la prioridad de alertas, imprime un resumen OK/FALLO/AVISO (AVISO = no había datos para comprobarlo) y al final
  BORRA lo que creó. Úsala solo en una base de desarrollo: no corre dentro de una transacción (los procedimientos de AIA usan
  XACT_ABORT y un error esperado dejaría inservible una transacción externa), así que la limpieza es explícita.
  Si se corta a la mitad, volver a correrla es seguro: borra primero los tickets de prueba (TKAIA-T*) de la corrida anterior.
    sqlcmd -S "localhost\SQLEXPRESS" -d SIGRA -E -C -I -b -f 65001 -i AIA-Parte3_Pruebas.sql
  (si usas usuario y contraseña de SQL en lugar de -E: -U usuario -P contraseña)
  Los conjuntos de resultados que salen son para mirar; lo que cuenta es el resumen del final.
*/
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO
DECLARE @R TABLE (Orden INT IDENTITY(1, 1), Prueba NVARCHAR(200), Resultado VARCHAR(6));
DECLARE @D TABLE (Candidatos INT, Nuevos INT, ReglaActiva BIT);
DECLARE @Admin INT = (SELECT TOP 1 u.IdUsuario FROM Usuario u INNER JOIN Rol r ON r.IdRol = u.IdRol
                      WHERE r.Nombre COLLATE Latin1_General_CI_AI = N'Administrador del sistema' ORDER BY u.IdUsuario);
DECLARE @IdCliente INT = (SELECT TOP 1 IdCliente FROM Cliente WHERE Activo = 1 ORDER BY IdCliente);
DECLARE @IdEquipo INT = (SELECT TOP 1 IdEquipo FROM Equipo ORDER BY IdEquipo);
DECLARE @Serie VARCHAR(50) = (SELECT NumeroSerie FROM Equipo WHERE IdEquipo = @IdEquipo);
DECLARE @Err NVARCHAR(400), @Id BIGINT, @Clave NVARCHAR(120), @N INT;

IF @Admin IS NULL OR @IdCliente IS NULL OR @IdEquipo IS NULL
    THROW 50001, N'Faltan datos base: un administrador, un cliente activo y un equipo. Corre la sincronización con los datos de prueba.', 1;

-- Limpieza de una corrida anterior que se haya cortado.
DELETE te FROM TicketEquipo te INNER JOIN Ticket t ON t.IdTicket = te.IdTicket WHERE t.CodigoSeguimiento LIKE 'TKAIA-T_';
DELETE FROM Ticket WHERE CodigoSeguimiento LIKE 'TKAIA-T_';

-- Foto del estado actual para dejar todo igual al terminar.
DECLARE @MaxSug BIGINT = ISNULL((SELECT MAX(IdSugerencia) FROM AiaSugerencia), 0);
DECLARE @MaxAcc BIGINT = ISNULL((SELECT MAX(IdAccion) FROM AiaAccion), 0);
DECLARE @MaxNot BIGINT = ISNULL((SELECT MAX(IdNotificacion) FROM Notificacion), 0);
DECLARE @PunPrev TABLE (ClaveAlerta NVARCHAR(120), NivelManual VARCHAR(10), MotivoManual NVARCHAR(300), IdUsuarioManual INT, FechaManual DATETIME2);
INSERT @PunPrev SELECT ClaveAlerta, NivelManual, MotivoManual, IdUsuarioManual, FechaManual FROM AiaPuntaje;
DECLARE @ReglaPrev TABLE (IdRegla INT, Condicion NVARCHAR(500), Accion NVARCHAR(200), Resp NVARCHAR(100), Params NVARCHAR(MAX), Activa BIT, Version INT, Fecha DATETIME2, IdUsuario INT);
INSERT @ReglaPrev SELECT IdRegla, Condicion, Accion, ResponsableEscalamiento, ParametrosJson, Activa, Version, FechaModificacion, IdUsuarioModifico
FROM AiaRegla WHERE Codigo = 'FALLAS_REPETIDAS_SERIE';

BEGIN TRY

PRINT '=== 1. Reglas iniciales ===';
EXEC sp_AiaRegla_Listar;
INSERT @R (Prueba, Resultado) SELECT N'Existen las 5 reglas iniciales', CASE WHEN COUNT(*) = 5 THEN 'OK' ELSE 'FALLO' END FROM AiaRegla;

PRINT '=== 2. Validaciones (deben dar error) ===';
SET @Err = NULL; BEGIN TRY EXEC sp_AiaRegla_Probar 'FALLAS_REPETIDAS_SERIE', N'{"umbralFallas":0,"periodoAnalisisDias":90}'; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
PRINT @Err; INSERT @R VALUES (N'Probar rechaza umbral en cero', CASE WHEN @Err LIKE N'%mayor a cero%' THEN 'OK' ELSE 'FALLO' END);
SET @Err = NULL; BEGIN TRY EXEC sp_AiaRegla_Probar 'ASISTENTE_GENERAL', N'{"umbralConfianza":150}'; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
PRINT @Err; INSERT @R VALUES (N'Probar rechaza confianza mayor a 100', CASE WHEN @Err LIKE N'%entre 0 y 100%' THEN 'OK' ELSE 'FALLO' END);
SET @Err = NULL; BEGIN TRY EXEC sp_AiaRegla_Probar 'PRIORIDAD_ALERTAS', N'{"pesoUrgencia":30,"pesoDiaAtraso":1,"topeDiasAtraso":30,"umbralCritica":50,"umbralAlta":70,"umbralMedia":40}'; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
PRINT @Err; INSERT @R VALUES (N'Probar rechaza umbrales de prioridad desordenados', CASE WHEN @Err LIKE N'%debe ser mayor%' THEN 'OK' ELSE 'FALLO' END);
SET @Err = NULL; BEGIN TRY EXEC sp_AiaRegla_Guardar 'FALLAS_REPETIDAS_SERIE', N'x', N'x', N'x', N'{"periodoAnalisisDias":-5}', 1, @Admin; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
PRINT @Err; INSERT @R VALUES (N'Guardar rechaza período negativo', CASE WHEN @Err LIKE N'%periodoAnalisisDias%' THEN 'OK' ELSE 'FALLO' END);
SET @Err = NULL; BEGIN TRY EXEC sp_AiaRegla_Guardar 'FALLAS_REPETIDAS_SERIE', N'', N'x', N'x', N'{}', 1, @Admin; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
PRINT @Err; INSERT @R VALUES (N'Guardar rechaza regla incompleta', CASE WHEN @Err LIKE N'%incompleta%' THEN 'OK' ELSE 'FALLO' END);

PRINT '=== 3. Simulación (Probar) con los valores vigentes ===';
EXEC sp_AiaRegla_Probar 'FALLAS_REPETIDAS_SERIE';
EXEC sp_AiaRegla_Probar 'CLIENTE_ANOMALIAS';
EXEC sp_AiaRegla_Probar 'CLASIFICACION_TICKET';
EXEC sp_AiaRegla_Probar 'PRIORIDAD_ALERTAS';

PRINT '=== 4. Datos de ejemplo: 3 fallas del mismo equipo + 1 mantenimiento, todos del mismo cliente ===';
INSERT Ticket (IdCliente, CodigoSeguimiento, TipoServicio, Estado, FechaRecepcion, DescripcionProblema)
VALUES (@IdCliente, 'TKAIA-T1', N'Reparación', 'Creada', DATEADD(DAY, -20, SYSUTCDATETIME()), N'Prueba AIA: no enciende'),
       (@IdCliente, 'TKAIA-T2', N'Garantía', 'Creada', DATEADD(DAY, -12, SYSUTCDATETIME()), N'Prueba AIA: se apaga sola'),
       (@IdCliente, 'TKAIA-T3', N'Reparación', 'Creada', DATEADD(DAY, -5, SYSUTCDATETIME()), N'Prueba AIA: sin señal'),
       (@IdCliente, 'TKAIA-T4', N'Mantenimiento preventivo', 'Creada', DATEADD(DAY, -3, SYSUTCDATETIME()), N'Prueba AIA: mantenimiento (no es falla)');
INSERT TicketEquipo (IdTicket, IdEquipo, NumeroSerie, Problema)
SELECT IdTicket, @IdEquipo, @Serie, DescripcionProblema FROM Ticket WHERE CodigoSeguimiento LIKE 'TKAIA-T_';

PRINT '--- Probar con umbral 3 en 90 días: debe detectar al menos el equipo de prueba';
EXEC sp_AiaRegla_Probar 'FALLAS_REPETIDAS_SERIE', N'{"umbralFallas":3,"periodoAnalisisDias":90}';

PRINT '=== 5. Detección de fallas repetidas ===';
DELETE @D; INSERT @D EXEC sp_AiaFallas_Detectar;
INSERT @R SELECT N'Fallas: la primera corrida crea al menos un aviso', CASE WHEN Nuevos >= 1 THEN 'OK' ELSE 'FALLO' END FROM @D;
SET @Id = (SELECT TOP 1 IdSugerencia FROM AiaSugerencia WHERE ClaveUnica = CONCAT(N'FALLAS:', UPPER(@Serie)) AND Estado = 'Pendiente');
INSERT @R VALUES (N'Fallas: el equipo de prueba tiene su aviso pendiente', CASE WHEN @Id IS NOT NULL THEN 'OK' ELSE 'FALLO' END);
SELECT IdSugerencia, Tipo, Titulo, Estado, Confianza, ClaveUnica FROM AiaSugerencia WHERE Tipo = 'FallaRepetida';
SELECT TOP 5 IdUsuario, Titulo, Tipo FROM Notificacion WHERE Tipo = 'AvisoIA' ORDER BY IdNotificacion DESC;
INSERT @R SELECT N'Fallas: el aviso llegó a la campana', CASE WHEN COUNT(*) >= 1 THEN 'OK' ELSE 'FALLO' END FROM Notificacion WHERE Tipo = 'AvisoIA';

DELETE @D; INSERT @D EXEC sp_AiaFallas_Detectar;
INSERT @R SELECT N'Fallas: repetir la detección no duplica avisos', CASE WHEN Nuevos = 0 THEN 'OK' ELSE 'FALLO' END FROM @D;
INSERT @R SELECT N'Fallas: sigue habiendo un solo aviso pendiente por equipo', CASE WHEN COUNT(*) = COUNT(DISTINCT ClaveUnica) THEN 'OK' ELSE 'FALLO' END
FROM AiaSugerencia WHERE Tipo = 'FallaRepetida' AND Estado = 'Pendiente';

PRINT '=== 6. Decisión del responsable (AIA-005) ===';
SET @Err = NULL; BEGIN TRY EXEC sp_AiaSugerencia_Resolver @Id, 'Atendida', @Admin; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
PRINT @Err; INSERT @R VALUES (N'Resolver exige una decisión en las fallas repetidas', CASE WHEN @Err LIKE N'%Elija una decisión%' THEN 'OK' ELSE 'FALLO' END);
EXEC sp_AiaSugerencia_Resolver @Id, 'Atendida', @Admin, 'SolicitarBaja', N'Prueba: el equipo ya no es reparable';
INSERT @R SELECT N'Resolver guarda decisión y observación', CASE WHEN Estado = 'Atendida' AND Decision = 'SolicitarBaja' AND MotivoDecision IS NOT NULL THEN 'OK' ELSE 'FALLO' END
FROM AiaSugerencia WHERE IdSugerencia = @Id;
DELETE @D; INSERT @D EXEC sp_AiaFallas_Detectar;
INSERT @R SELECT N'Fallas: tras decidir no vuelve a avisar sin fallas nuevas', CASE WHEN Nuevos = 0 THEN 'OK' ELSE 'FALLO' END FROM @D;
INSERT Ticket (IdCliente, CodigoSeguimiento, TipoServicio, Estado, DescripcionProblema)
VALUES (@IdCliente, 'TKAIA-T5', N'Reparación', 'Creada', N'Prueba AIA: nueva falla');
INSERT TicketEquipo (IdTicket, IdEquipo, NumeroSerie, Problema) SELECT IdTicket, @IdEquipo, @Serie, DescripcionProblema FROM Ticket WHERE CodigoSeguimiento = 'TKAIA-T5';
DELETE @D; INSERT @D EXEC sp_AiaFallas_Detectar;
INSERT @R SELECT N'Fallas: con una falla nueva vuelve a avisar', CASE WHEN Nuevos >= 1 THEN 'OK' ELSE 'FALLO' END FROM @D;

PRINT '=== 7. Clientes con muchos reportes (AIA-007) ===';
DELETE @D; INSERT @D EXEC sp_AiaClienteAnomalias_Detectar;
INSERT @R SELECT N'Clientes: crea el aviso del cliente de prueba', CASE WHEN EXISTS (SELECT 1 FROM AiaSugerencia WHERE ClaveUnica = CONCAT(N'CLIENTE:', @IdCliente) AND Estado = 'Pendiente') THEN 'OK' ELSE 'FALLO' END FROM @D;
SELECT IdSugerencia, Tipo, Titulo, Estado, IdUsuarioDestino, ClaveUnica FROM AiaSugerencia WHERE Tipo = 'ClienteAnomalias';
DELETE @D; INSERT @D EXEC sp_AiaClienteAnomalias_Detectar;
INSERT @R SELECT N'Clientes: repetir la detección no duplica avisos', CASE WHEN Nuevos = 0 THEN 'OK' ELSE 'FALLO' END FROM @D;

PRINT '=== 8. Revisión del administrador (AIA-009) ===';
SET @Id = (SELECT TOP 1 IdSugerencia FROM AiaSugerencia WHERE Estado = 'Pendiente' ORDER BY IdSugerencia);
SET @Err = NULL; BEGIN TRY EXEC sp_AiaSugerencia_Revisar @Id, 0, @Admin; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
PRINT @Err; INSERT @R VALUES (N'Revisar: rechazar exige corrección y motivo', CASE WHEN @Err LIKE N'%corrección y el motivo%' THEN 'OK' ELSE 'FALLO' END);
EXEC sp_AiaSugerencia_Revisar @Id, 0, @Admin, N'Debía continuar el servicio', N'Prueba: criterio equivocado';
INSERT @R SELECT N'Revisar: guarda la corrección al rechazar', CASE WHEN RevisionEstado = 'Rechazada' AND RevisionCorreccion IS NOT NULL THEN 'OK' ELSE 'FALLO' END FROM AiaSugerencia WHERE IdSugerencia = @Id;

PRINT '=== 9. Prioridad de alertas (AIA-006) ===';
EXEC sp_Alertas_Unificadas;
SELECT @N = COUNT(*) FROM AiaPuntaje;
INSERT @R VALUES (N'Alertas: se guardó el puntaje de las alertas', CASE WHEN @N > 0 THEN 'OK' ELSE 'AVISO' END);
SET @Clave = (SELECT TOP 1 ClaveAlerta FROM AiaPuntaje ORDER BY Puntaje DESC, ClaveAlerta);
IF @Clave IS NULL
    INSERT @R VALUES (N'Alertas: no hay alertas en esta base, no se pudo probar el ajuste manual', 'AVISO');
ELSE
BEGIN
    SET @Err = NULL; BEGIN TRY EXEC sp_AiaPuntaje_AjusteManual @Clave, 'Baja', N'', @Admin; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
    PRINT @Err; INSERT @R VALUES (N'Ajuste manual exige motivo', CASE WHEN @Err LIKE N'%motivo%' THEN 'OK' ELSE 'FALLO' END);
    EXEC sp_AiaPuntaje_AjusteManual @Clave, 'Baja', N'Prueba: ya se está atendiendo por teléfono', @Admin;
    INSERT @R SELECT N'Ajuste manual conserva el nivel calculado', CASE WHEN NivelManual = 'Baja' AND Nivel IS NOT NULL AND MotivoManual IS NOT NULL THEN 'OK' ELSE 'FALLO' END FROM AiaPuntaje WHERE ClaveAlerta = @Clave;
    EXEC sp_Alertas_Unificadas;
    INSERT @R SELECT N'Tras recalcular, el ajuste manual sigue vigente', CASE WHEN NivelManual = 'Baja' THEN 'OK' ELSE 'FALLO' END FROM AiaPuntaje WHERE ClaveAlerta = @Clave;
END;
PRINT '--- Probar prioridad con otros valores';
EXEC sp_AiaRegla_Probar 'PRIORIDAD_ALERTAS', N'{"pesoUrgencia":40,"pesoDiaAtraso":2,"topeDiasAtraso":20,"umbralCritica":110,"umbralAlta":80,"umbralMedia":50}';

PRINT '=== 10. Configuración versionada (AIA-008) ===';
EXEC sp_AiaRegla_Guardar 'FALLAS_REPETIDAS_SERIE', N'Un equipo acumula el umbral de fallas', N'Crear aviso', N'Coordinador técnico', N'{"umbralFallas":2,"periodoAnalisisDias":60}', 1, @Admin, N'Prueba de cambio';
INSERT @R SELECT N'Guardar crea la versión 2 y conserva la 1', CASE WHEN (SELECT COUNT(*) FROM AiaReglaVersion v INNER JOIN AiaRegla r ON r.IdRegla = v.IdRegla WHERE r.Codigo = 'FALLAS_REPETIDAS_SERIE') = 2 THEN 'OK' ELSE 'FALLO' END;
EXEC sp_AiaRegla_Historial 'FALLAS_REPETIDAS_SERIE';

PRINT '=== 11. Historial del agente (AIA-010) ===';
EXEC sp_AiaAccion_Consultar @Pagina = 1, @TamanoPagina = 10;
SET @Id = (SELECT TOP 1 IdAccion FROM AiaAccion ORDER BY IdAccion DESC);
EXEC sp_AiaAccion_Detalle @Id;
INSERT @R SELECT N'Historial: hay eventos registrados', CASE WHEN COUNT(*) >= 4 THEN 'OK' ELSE 'FALLO' END FROM AiaAccion;
SET @Err = NULL; BEGIN TRY EXEC sp_AiaAccion_Consultar @Desde = '2026-12-31', @Hasta = '2026-01-01'; END TRY BEGIN CATCH SET @Err = ERROR_MESSAGE(); END CATCH;
PRINT @Err; INSERT @R VALUES (N'Historial: rechaza fechas invertidas', CASE WHEN @Err LIKE N'%fecha inicial%' THEN 'OK' ELSE 'FALLO' END);

END TRY
BEGIN CATCH
    INSERT @R VALUES (LEFT(CONCAT(N'ERROR INESPERADO en la línea ', ERROR_LINE(), N' de ', ISNULL(ERROR_PROCEDURE(), N'la prueba'), N': ', ERROR_MESSAGE()), 200), 'FALLO');
    PRINT CONCAT('ERROR INESPERADO: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ', ', ISNULL(ERROR_PROCEDURE(), 'prueba'), ')');
END CATCH;

-- Limpieza: deja la base como estaba.
BEGIN TRY
    DELETE FROM Notificacion WHERE IdNotificacion > @MaxNot AND Tipo = 'AvisoIA';
    DELETE FROM AiaAccion WHERE IdAccion > @MaxAcc;
    DELETE FROM AiaSugerencia WHERE IdSugerencia > @MaxSug;
    UPDATE p SET NivelManual = s.NivelManual, MotivoManual = s.MotivoManual, IdUsuarioManual = s.IdUsuarioManual, FechaManual = s.FechaManual
    FROM AiaPuntaje p INNER JOIN @PunPrev s ON s.ClaveAlerta = p.ClaveAlerta;
    DELETE p FROM AiaPuntaje p WHERE NOT EXISTS (SELECT 1 FROM @PunPrev s WHERE s.ClaveAlerta = p.ClaveAlerta);
    DELETE v FROM AiaReglaVersion v INNER JOIN @ReglaPrev r ON r.IdRegla = v.IdRegla WHERE v.Version > r.Version;
    UPDATE g SET Condicion = r.Condicion, Accion = r.Accion, ResponsableEscalamiento = r.Resp, ParametrosJson = r.Params, Activa = r.Activa,
                 Version = r.Version, FechaModificacion = r.Fecha, IdUsuarioModifico = r.IdUsuario
    FROM AiaRegla g INNER JOIN @ReglaPrev r ON r.IdRegla = g.IdRegla;
    DELETE te FROM TicketEquipo te INNER JOIN Ticket t ON t.IdTicket = te.IdTicket WHERE t.CodigoSeguimiento LIKE 'TKAIA-T_';
    DELETE FROM Ticket WHERE CodigoSeguimiento LIKE 'TKAIA-T_';
    INSERT @R VALUES (N'Limpieza: se borró todo lo que creó la prueba', 'OK');
END TRY
BEGIN CATCH
    INSERT @R VALUES (LEFT(CONCAT(N'La limpieza falló, revisar a mano: ', ERROR_MESSAGE()), 200), 'FALLO');
END CATCH;

PRINT '=== RESUMEN ===';
SELECT Orden, Prueba, Resultado FROM @R ORDER BY Orden;
SELECT SUM(CASE WHEN Resultado = 'OK' THEN 1 ELSE 0 END) AS Correctas, SUM(CASE WHEN Resultado = 'FALLO' THEN 1 ELSE 0 END) AS Fallidas FROM @R;
GO
