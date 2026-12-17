using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.DA.Repositorios;

public class GirasDA(IConexionFactory factory) : IGirasDA
{
    public async Task<string?> CodigoAsync(int idGira)
    {
        using var c = factory.CrearConexion();
        return await c.ExecuteScalarAsync<string?>("SELECT dbo.fn_CodigoGira(@IdGira)", new { IdGira = idGira });
    }

    public async Task<AvisoGiraDto?> DatosAvisoAsync(int idGira)
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SELECT g.IdGira, dbo.fn_CodigoGira(g.IdGira) AS Codigo, g.Nombre, g.FechaInicio, g.IdCoordinador,
                   (SELECT COUNT(*) FROM GiraTecnico t WHERE t.IdGira = g.IdGira AND t.FechaRegreso IS NULL) AS SinRegreso,
                   (SELECT MAX(t.FechaRegreso) FROM GiraTecnico t WHERE t.IdGira = g.IdGira) AS UltimoRegreso
            FROM Gira g WHERE g.IdGira = @IdGira
            """;
        return await c.QuerySingleOrDefaultAsync<AvisoGiraDto>(sql, new { IdGira = idGira });
    }

    public async Task<ConfiguracionGirasDto> ConfiguracionAsync()
    {
        using var c = factory.CrearConexion();
        return await c.QuerySingleAsync<ConfiguracionGirasDto>("SELECT MinutosJornada FROM ConfiguracionGiras WHERE Id=1");
    }

    public async Task GuardarConfiguracionAsync(int minutos, int idUsuario)
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DECLARE @Anterior INT;
            SELECT @Anterior=MinutosJornada FROM ConfiguracionGiras WITH(UPDLOCK,HOLDLOCK) WHERE Id=1;
            IF @Anterior IS NULL THROW 50001, 'No existe la configuración de giras.', 1;
            UPDATE ConfiguracionGiras SET MinutosJornada=@Minutos WHERE Id=1;
            DECLARE @Detalle NVARCHAR(MAX)=(SELECT @Anterior AS minutosAnteriores,@Minutos AS minutosNuevos FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
            INSERT Auditoria(IdUsuario,Modulo,Entidad,IdEntidad,Accion,Detalle)
            VALUES(@IdUsuario,'Giras','Gira',NULL,'Configurar jornada',@Detalle);
            COMMIT;
            """;
        try { await c.ExecuteAsync(sql, new { Minutos = minutos, IdUsuario = idUsuario }); }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
    }

    public async Task GuardarCoordenadasAsync(int idGira, int idGiraCliente, int idUsuario, CoordenadasGiraDto dto)
    {
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_CoordenadasCliente", new { IdGira = idGira, IdGiraCliente = idGiraCliente,
                IdUsuario = idUsuario, dto.Latitud, dto.Longitud }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205) { throw new ConflictoDatosException("La gira cambió. Actualizá los datos."); }
    }

    public async Task<List<AuditoriaGiraDto>> AuditoriaAsync(FiltroAuditoriaGirasDto filtro)
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SELECT a.IdAuditoria,a.IdEntidad AS IdGira,dbo.fn_CodigoGira(a.IdEntidad) AS CodigoGira,a.IdUsuario,COALESCE(u.Nombre,'Sistema') AS Usuario,
                   a.Accion,DATEADD(HOUR,-6,a.Fecha) AS Fecha,a.Detalle
            FROM Auditoria a LEFT JOIN Usuario u ON u.IdUsuario=a.IdUsuario
            WHERE a.Modulo='Giras' AND a.Entidad='Gira'
              AND (@IdGira IS NULL OR a.IdEntidad=@IdGira)
              AND (@IdUsuario IS NULL OR a.IdUsuario=@IdUsuario)
              AND (@Desde IS NULL OR a.Fecha>=DATEADD(HOUR,6,@Desde))
              AND (@Hasta IS NULL OR a.Fecha<DATEADD(DAY,1,DATEADD(HOUR,6,@Hasta)))
            ORDER BY a.Fecha DESC,a.IdAuditoria DESC
            """;
        var eventos = (await c.QueryAsync<AuditoriaGiraDto>(sql, new { filtro.IdGira, filtro.IdUsuario, Desde = filtro.Desde?.Date, Hasta = filtro.Hasta?.Date })).ToList();
        await DescripcionAuditoriaGiras.CompletarAsync(c, eventos);
        return eventos;
    }

    public async Task<List<BoletaPendienteGiraDto>> BoletasPendientesAsync(int idUsuario, bool soloAsignadas)
    {
        using var conexion = factory.CrearConexion();
        const string sql = """
            SELECT g.IdGira, g.Codigo AS CodigoGira, t.IdTicket, tg.NumeroBoleta, c.Empresa AS Cliente, t.Estado, t.FechaRecepcion
            FROM dbo.Gira g
            JOIN dbo.GiraTicket gt ON gt.IdGira = g.IdGira
            JOIN dbo.Ticket t ON t.IdTicket = gt.IdTicket
            JOIN dbo.Cliente c ON c.IdCliente = t.IdCliente
            LEFT JOIN dbo.TicketGestion tg ON tg.IdTicket = t.IdTicket
            WHERE g.Estado = 'Cerrada' AND t.Activo = 1 AND t.Estado NOT IN ('Cerrada', 'Cancelada')
              AND (@SoloAsignadas = 0 OR EXISTS (
                  SELECT 1 FROM dbo.GiraTecnico asignacion
                  WHERE asignacion.IdGira = g.IdGira AND asignacion.IdUsuario = @IdUsuario))
            ORDER BY t.FechaRecepcion, t.IdTicket, g.IdGira;
            """;
        return (await conexion.QueryAsync<BoletaPendienteGiraDto>(sql, new { IdUsuario = idUsuario, SoloAsignadas = soloAsignadas })).ToList();
    }

    public async Task<List<VentaGiraDto>> VentasAsync(int? idGira)
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SELECT v.IdGiraVenta, v.IdGira, dbo.fn_CodigoGira(v.IdGira) AS CodigoGira, c.Empresa AS Cliente,
                CONCAT(e.NumeroSerie, ' · ', m.Marca, ' ', m.Modelo) AS Equipo,
                v.Cantidad, v.Monto, v.Estado, v.Fecha
            FROM GiraVenta v JOIN Cliente c ON c.IdCliente=v.IdCliente
            JOIN Equipo e ON e.IdEquipo=v.IdEquipo JOIN ModeloEquipo m ON m.IdModelo=e.IdModelo
            WHERE @IdGira IS NULL OR v.IdGira=@IdGira ORDER BY v.Fecha DESC,v.IdGiraVenta DESC
            """;
        return (await c.QueryAsync<VentaGiraDto>(sql, new { IdGira = idGira })).ToList();
    }

    public async Task<List<OpcionGiraDto>> EquiposAsync()
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SELECT e.IdEquipo AS Id, CONCAT(e.NumeroSerie, ' · ', m.Marca, ' ', m.Modelo, ' · ', e.Estado, ' (', e.Cantidad, ')') AS Nombre
            FROM Equipo e JOIN ModeloEquipo m ON m.IdModelo=e.IdModelo
            WHERE e.Estado<>'Dado de baja' ORDER BY e.NumeroSerie
            """;
        return (await c.QueryAsync<OpcionGiraDto>(sql)).ToList();
    }

    public async Task ActualizarEquiposAsync(int idGira, int idGiraCliente, int idUsuario, ActualizarEquiposGiraDto dto)
    {
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_ActualizarEquipos", new { IdGira = idGira, IdGiraCliente = idGiraCliente,
                IdUsuario = idUsuario, dto.IdTecnico, dto.IdEquipoManual }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001 || ex.Number == 50004) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205 or 2601 or 2627) { throw new ConflictoDatosException("La parada o una boleta cambió. Actualizá los datos."); }
    }

    public async Task FormalizarExpressAsync(int idGira, FormalizarGiraExpressDto dto, int idUsuario)
    {
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_FormalizarExpress", new { IdGira = idGira, IdUsuario = idUsuario, dto.Nombre, dto.Objetivo,
                dto.IdVehiculo, Tecnicos = JsonSerializer.Serialize(dto.Tecnicos), dto.ConfirmarTecnicosOcupados
            }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number == 50003) { throw new ConfirmacionRequeridaException(ex.Message, "TECNICO_OCUPADO"); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205) { throw new ConflictoDatosException("La planificación cambió. Intente nuevamente."); }
    }

    public async Task<int> CrearExpressAsync(CrearGiraExpressDto dto, int idUsuario)
    {
        using var c = factory.CrearConexion();
        try
        {
            return await c.ExecuteScalarAsync<int>("sp_Gira_CrearExpress", new { dto.IdCliente, dto.IdTecnico, dto.Motivo, IdUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205) { throw new ConflictoDatosException("La planificación cambió. Intente nuevamente."); }
    }

    public async Task CerrarAsync(int idGira, int idUsuario, CerrarGiraDto dto)
    {
        // El regreso lo registra cada técnico desde la gira. Si todos lo marcaron, el cierre usa la última hora
        // registrada y no la hora en que el coordinador confirma; la hora manual queda solo para excepciones.
        var regresoDeTecnicos = false;
        if (dto.RegresoManual is null && await DatosAvisoAsync(idGira) is { SinRegreso: 0, UltimoRegreso: { } ultimo })
        {
            dto.RegresoManual = ultimo;
            regresoDeTecnicos = true;
        }
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_Cerrar", new { IdGira = idGira, IdUsuario = idUsuario,
                dto.ConfirmarBoletasPendientes, dto.ConfirmarRegresosPendientes, dto.ExcepcionRegreso,
                dto.Observaciones, dto.Incidentes, dto.AtencionAdicional, dto.SalidaManual, dto.RegresoManual, dto.MotivoBoletasAbiertas,
                Ventas = JsonSerializer.Serialize(dto.Ventas, new JsonSerializerOptions(JsonSerializerDefaults.Web)), dto.ConfirmarSinStock
            }, commandType: CommandType.StoredProcedure);
            if (regresoDeTecnicos)
                await c.ExecuteAsync("UPDATE Gira SET RegresoIngresadoManual = 0 WHERE IdGira = @IdGira AND Estado = 'Cerrada'", new { IdGira = idGira });
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number == 50003) { throw new ConfirmacionRequeridaException(ex.Message, "BOLETAS_PENDIENTES"); }
        catch (SqlException ex) when (ex.Number == 50004) { throw new ConfirmacionRequeridaException(ex.Message, "REGRESOS_PENDIENTES"); }
        catch (SqlException ex) when (ex.Number == 50005) { throw new ConfirmacionRequeridaException(ex.Message, "VENTAS_SIN_STOCK"); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205) { throw new ConflictoDatosException("La gira cambió. Actualizá los datos."); }
    }

    public async Task<List<BoletaFuenteResumenGiraDto>> ObtenerBoletasResumenAsync(int idGira, CancellationToken cancelacion)
    {
        using var conexion = factory.CrearConexion();
        const string sql = """
            WITH Asociadas AS (
                SELECT IdTicket FROM dbo.GiraTicket WHERE IdGira = @IdGira
                UNION
                SELECT e.IdTicket
                FROM dbo.GiraClienteEquipo e JOIN dbo.GiraCliente c ON c.IdGiraCliente = e.IdGiraCliente
                WHERE c.IdGira = @IdGira AND e.IdTicket IS NOT NULL
                UNION
                SELECT e.IdTicketExistente
                FROM dbo.GiraClienteEquipo e JOIN dbo.GiraCliente c ON c.IdGiraCliente = e.IdGiraCliente
                WHERE c.IdGira = @IdGira AND e.IdTicketExistente IS NOT NULL
            )
            SELECT t.IdTicket, tg.NumeroBoleta, t.TipoServicio,
                COALESCE(NULLIF(JSON_VALUE(tg.TrabajoJson, '$.resolucion'), ''), r.Resolucion) AS Resolucion,
                eq.Equipos,
                COALESCE(f.Facturas, NULLIF(JSON_VALUE(tg.TrabajoJson, '$.numeroFactura'), ''), r.NumeroFactura) AS Facturas,
                COALESCE(ga.Garantias,
                    CASE WHEN COALESCE(NULLIF(JSON_VALUE(tg.TrabajoJson, '$.casoProveedor'), ''), r.CasoProveedor) IS NOT NULL
                    THEN CONCAT_WS(N' · ', NULLIF(JSON_VALUE(tg.TrabajoJson, '$.proveedor'), ''),
                        N'Caso ' + COALESCE(NULLIF(JSON_VALUE(tg.TrabajoJson, '$.casoProveedor'), ''), r.CasoProveedor)) END) AS Garantias
            FROM Asociadas a
            JOIN dbo.Ticket t ON t.IdTicket = a.IdTicket
            JOIN dbo.Gira gira ON gira.IdGira = @IdGira AND gira.Estado = 'Cerrada'
            LEFT JOIN dbo.TicketGestion tg ON tg.IdTicket = t.IdTicket
            OUTER APPLY (
                SELECT TOP (1) Resolucion, NumeroFactura, CasoProveedor
                FROM dbo.Reparacion WHERE IdTicket = t.IdTicket ORDER BY IdReparacion DESC
            ) r
            OUTER APPLY (
                SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), CONCAT_WS(N' ', NULLIF(e.Marca, ''), NULLIF(e.Modelo, ''),
                    N'Serie ' + NULLIF(e.NumeroSerie, ''))), N'; ') WITHIN GROUP (ORDER BY e.IdTicketEquipo) AS Equipos
                FROM dbo.TicketEquipo e WHERE e.IdTicket = t.IdTicket
            ) eq
            OUTER APPLY (
                SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), CONCAT(f.NumeroFactura, N' (', f.Estado, N')')), N'; ')
                    WITHIN GROUP (ORDER BY f.IdFactura) AS Facturas
                FROM dbo.Factura f WHERE f.IdTicket = t.IdTicket
            ) f
            OUTER APPLY (
                SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), CONCAT_WS(N' · ', g.Proveedor, N'Caso ' + g.CasoProveedor,
                    NULLIF(e.Modelo, ''), N'Serie ' + NULLIF(e.NumeroSerie, ''))), N'; ')
                    WITHIN GROUP (ORDER BY g.IdGarantia) AS Garantias
                FROM dbo.GarantiaTicket g JOIN dbo.TicketEquipo e ON e.IdTicketEquipo = g.IdTicketEquipo
                WHERE g.IdTicket = t.IdTicket
            ) ga
            WHERE t.Activo = 1 AND t.Estado = 'Cerrada'
            ORDER BY tg.NumeroBoleta, t.IdTicket
            """;
        var boletas = await conexion.QueryAsync<BoletaFuenteResumenGiraDto>(
            new CommandDefinition(sql, new { IdGira = idGira }, cancellationToken: cancelacion));
        return boletas.ToList();
    }

    public async Task GuardarResumenEjecutivoAsync(int idGira, ResumenEjecutivoGiraDto resumen, CancellationToken cancelacion)
    {
        using var conexion = factory.CrearConexion();
        const string sql = """
            INSERT INTO dbo.GiraResumenEjecutivo (IdGira, Estado, Texto, Detalle, CantidadBoletas)
            SELECT g.IdGira, @Estado, @Texto, @Detalle, @CantidadBoletas
            FROM dbo.Gira g
            WHERE g.IdGira = @IdGira AND g.Estado = 'Cerrada'
              AND NOT EXISTS (
                SELECT 1 FROM dbo.GiraResumenEjecutivo WITH (UPDLOCK, HOLDLOCK) WHERE IdGira = g.IdGira);
            """;
        await conexion.ExecuteAsync(new CommandDefinition(sql,
            new { IdGira = idGira, resumen.Estado, resumen.Texto, resumen.Detalle, resumen.CantidadBoletas },
            cancellationToken: cancelacion));
    }

    public async Task<ResumenEjecutivoGiraDto?> ObtenerResumenEjecutivoAsync(int idGira, CancellationToken cancelacion)
    {
        using var conexion = factory.CrearConexion();
        const string sql = """
            SELECT COALESCE(r.Estado, 'NoGenerado') AS Estado, r.Texto, r.Detalle,
                   COALESCE(r.CantidadBoletas, 0) AS CantidadBoletas, r.FechaGeneracion
            FROM dbo.Gira g
            LEFT JOIN dbo.GiraResumenEjecutivo r ON r.IdGira = g.IdGira
            WHERE g.IdGira = @IdGira AND g.Estado = 'Cerrada'
            """;
        return await conexion.QuerySingleOrDefaultAsync<ResumenEjecutivoGiraDto>(
            new CommandDefinition(sql, new { IdGira = idGira }, cancellationToken: cancelacion));
    }

    public async Task<List<ChecklistGiraDto>> ChecklistAsync(int idGira, int idUsuario, bool soloAsignadas)
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SELECT Item, Obligatorio, Confirmado, IdEquipo, IdUsuarioConfirma, FechaConfirmacion FROM GiraChecklist c
            WHERE c.IdGira=@IdGira AND (@SoloAsignadas=0 OR EXISTS
                (SELECT 1 FROM GiraTecnico t WHERE t.IdGira=c.IdGira AND t.IdUsuario=@IdUsuario))
            ORDER BY Item
            """;
        return (await c.QueryAsync<ChecklistGiraDto>(sql, new { IdGira = idGira, IdUsuario = idUsuario, SoloAsignadas = soloAsignadas })).ToList();
    }

    public async Task OperacionTecnicoAsync(int idGira, int idUsuario, OperacionTecnicoGiraDto dto)
    {
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_OperacionTecnico", new { IdGira = idGira, IdUsuario = idUsuario, dto.Operacion, dto.Item, dto.IdGiraCliente, dto.IdEquipo, dto.ConfirmarConflicto }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number == 50003) { throw new ConfirmacionRequeridaException(ex.Message, "EQUIPO_NO_DISPONIBLE"); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205) { throw new ConflictoDatosException("La gira cambió. Actualizá los datos."); }
    }

    public async Task QuitarClienteAsync(int idGira, int idGiraCliente, int idUsuario)
    {
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_QuitarCliente", new { IdGira = idGira, IdGiraCliente = idGiraCliente, IdUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205) { throw new ConflictoDatosException("La parada o una de sus boletas cambió. Actualizá los datos."); }
    }

    public async Task OrdenarParadasAsync(int idGira, List<int> paradas, int idUsuario)
    {
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_OrdenarParadas", new { IdGira = idGira, IdUsuario = idUsuario, Orden = JsonSerializer.Serialize(paradas) }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205 or 2601 or 2627) { throw new ConflictoDatosException("La lista de paradas cambió. Actualizá la gira e intente nuevamente."); }
    }

    public async Task<List<OpcionGiraDto>> TecnicosGiraAsync(int idGira)
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<OpcionGiraDto>("SELECT u.IdUsuario AS Id, u.Nombre FROM GiraTecnico gt JOIN Usuario u ON u.IdUsuario=gt.IdUsuario WHERE gt.IdGira=@IdGira ORDER BY u.Nombre", new { IdGira = idGira })).ToList();
    }

    public async Task<List<OpcionGiraDto>> ClientesAsync()
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<OpcionGiraDto>("SELECT IdCliente AS Id, Empresa AS Nombre FROM Cliente WHERE Activo=1 ORDER BY Empresa")).ToList();
    }

    public async Task<List<ParadaGiraDto>> ParadasAsync(int idGira, int idUsuario, bool soloAsignadas)
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SELECT gc.IdGiraCliente, gc.IdCliente, c.Empresa AS Cliente, c.Direccion, c.Latitud, c.Longitud,
                   gc.OrdenVisita, gc.MinutosEstimados, gc.FechaLlegada, gc.IdTicketExpress, gc.IdTecnicoResponsable,
                   tg.NumeroBoleta AS NumeroBoletaExpress, t.Estado AS EstadoBoletaExpress, tg.IdTecnicoAsignado AS TecnicoBoletaExpress
            FROM GiraCliente gc JOIN Cliente c ON c.IdCliente=gc.IdCliente
            LEFT JOIN Ticket t ON t.IdTicket=gc.IdTicketExpress LEFT JOIN TicketGestion tg ON tg.IdTicket=t.IdTicket
            WHERE gc.IdGira=@IdGira AND (@SoloAsignadas=0 OR EXISTS
                (SELECT 1 FROM GiraTecnico gt WHERE gt.IdGira=gc.IdGira AND gt.IdUsuario=@IdUsuario))
            ORDER BY gc.OrdenVisita, gc.IdGiraCliente;
            SELECT gce.IdGiraCliente, e.IdEquipo, e.NumeroSerie, CONCAT(m.Marca, ' ', m.Modelo) AS Modelo,
                   gce.IdTicket, gce.IdTicketExistente, t.Estado, tg.NumeroBoleta, tg.IdTecnicoAsignado
            FROM GiraClienteEquipo gce JOIN GiraCliente gc ON gc.IdGiraCliente=gce.IdGiraCliente
            JOIN Equipo e ON e.IdEquipo=gce.IdEquipo JOIN ModeloEquipo m ON m.IdModelo=e.IdModelo
            LEFT JOIN Ticket t ON t.IdTicket=COALESCE(gce.IdTicket,gce.IdTicketExistente)
            LEFT JOIN TicketGestion tg ON tg.IdTicket=t.IdTicket
            WHERE gc.IdGira=@IdGira AND (@SoloAsignadas=0 OR EXISTS
                (SELECT 1 FROM GiraTecnico gt WHERE gt.IdGira=gc.IdGira AND gt.IdUsuario=@IdUsuario))
            ORDER BY e.NumeroSerie;
            """;
        using var resultados = await c.QueryMultipleAsync(sql, new { IdGira = idGira, IdUsuario = idUsuario, SoloAsignadas = soloAsignadas });
        var paradas = (await resultados.ReadAsync<ParadaGiraDto>()).ToList();
        var equipos = (await resultados.ReadAsync<EquipoGiraDto>()).ToList();
        foreach (var parada in paradas) parada.Equipos = equipos.Where(e => e.IdGiraCliente == parada.IdGiraCliente).ToList();
        return paradas;
    }

    public async Task AgregarClienteAsync(int idGira, AgregarClienteGiraDto dto, int idUsuario)
    {
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_AgregarCliente", new {
                IdGira = idGira, dto.IdCliente, dto.IdTecnico, IdUsuario = idUsuario, dto.MinutosEstimados
            }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205 or 2601 or 2627) { throw new ConflictoDatosException("La planificación cambió. Actualizá la gira e intente nuevamente."); }
    }

    public async Task CancelarAsync(int idGira, int idUsuario, string motivo)
    {
        using var c = factory.CrearConexion();
        try
        {
            await c.ExecuteAsync("sp_Gira_Cancelar", new { IdGira = idGira, IdUsuario = idUsuario, Motivo = motivo }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205) { throw new ConflictoDatosException(ex.Message); }
    }

    public async Task<List<GiraListadoDto>> ListarAsync(int idUsuario, bool soloAsignadas, bool historial)
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SELECT g.IdGira, g.Codigo, g.Nombre, g.Tipo, g.FechaInicioCR AS FechaInicio, g.Estado, g.MinutosEstimadosCierre, g.ExpressFormalizada,
                   g.FechaSalidaReal, g.FechaRegresoReal, g.SalidaIngresadaManual, g.RegresoIngresadoManual,
                   g.ObservacionesCierre, g.IncidentesCierre, g.AtencionAdicional, g.ExcepcionRegreso, g.MotivoBoletasAbiertas,
                   CAST(CASE WHEN g.Estado = 'Planificada' AND CONVERT(DATE, g.FechaInicioCR) < dbo.fn_HoyCR() THEN 1 ELSE 0 END AS BIT) AS Atrasada,
                   s.NombreSitio AS NombreSitioInstalacion, s.Latitud AS LatitudSitioInstalacion,
                   s.Longitud AS LongitudSitioInstalacion, s.PropiedadRadifax AS PropiedadRadifaxSitio,
                   s.ReferenciaAnalisis AS ReferenciaAnalisisSitio, s.IdGiraPrevia AS IdGiraPreviaSitio, dbo.fn_CodigoGira(s.IdGiraPrevia) AS CodigoGiraPreviaSitio,
                   s.IdEquipoPrevio AS IdEquipoPrevioSitio,
                   DATEDIFF(MINUTE, g.FechaSalidaReal, g.FechaRegresoReal) AS MinutosReales,
                   (SELECT COUNT(*) FROM GiraTicket gtx JOIN Ticket t ON t.IdTicket=gtx.IdTicket
                    WHERE gtx.IdGira=g.IdGira AND t.Activo=1 AND t.Estado NOT IN ('Cerrada','Cancelada')) AS BoletasPendientes,
                   (SELECT COUNT(*) FROM Ticket t WHERE t.Activo=1 AND t.Estado<>'Cancelada'
                    AND (EXISTS(SELECT 1 FROM GiraTicket x WHERE x.IdGira=g.IdGira AND x.IdTicket=t.IdTicket)
                      OR EXISTS(SELECT 1 FROM GiraCliente gc JOIN GiraClienteEquipo e ON e.IdGiraCliente=gc.IdGiraCliente
                                WHERE gc.IdGira=g.IdGira AND e.IdTicketExistente=t.IdTicket))) AS BoletasTotales,
                   (SELECT COUNT(*) FROM Ticket t WHERE t.Activo=1 AND t.Estado='Cerrada'
                    AND (EXISTS(SELECT 1 FROM GiraTicket x WHERE x.IdGira=g.IdGira AND x.IdTicket=t.IdTicket)
                      OR EXISTS(SELECT 1 FROM GiraCliente gc JOIN GiraClienteEquipo e ON e.IdGiraCliente=gc.IdGiraCliente
                                WHERE gc.IdGira=g.IdGira AND e.IdTicketExistente=t.IdTicket))) AS BoletasCerradas,
                   COALESCE((SELECT STRING_AGG(CONVERT(NVARCHAR(MAX), u.Nombre), ', ')
                       FROM GiraTecnico gt JOIN Usuario u ON u.IdUsuario=gt.IdUsuario WHERE gt.IdGira=g.IdGira), '') AS Tecnicos,
                   COALESCE((SELECT STRING_AGG(CONVERT(VARCHAR(MAX), gt.IdUsuario), ',')
                       FROM GiraTecnico gt WHERE gt.IdGira=g.IdGira), '') AS TecnicosIds
            FROM Gira g
            LEFT JOIN dbo.GiraSitioInstalacion s ON s.IdGira = g.IdGira
            WHERE (@Historial = 1 OR g.Estado <> 'Cancelada')
              AND (@SoloAsignadas = 0 OR EXISTS (
                  SELECT 1 FROM GiraTecnico asignacion
                  WHERE asignacion.IdGira = g.IdGira AND asignacion.IdUsuario = @IdUsuario))
            ORDER BY g.FechaInicioCR DESC, g.IdGira DESC
            """;
        return (await c.QueryAsync<GiraListadoDto>(sql, new { IdUsuario = idUsuario, SoloAsignadas = soloAsignadas, Historial = historial })).ToList();
    }

    public async Task<List<OpcionGiraDto>> TecnicosAsync()
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<OpcionGiraDto>("SELECT u.IdUsuario AS Id, u.Nombre FROM Usuario u JOIN Rol r ON r.IdRol=u.IdRol WHERE u.Activo=1 AND r.Activo=1 AND r.Nombre COLLATE Latin1_General_100_CI_AI='Tecnico' ORDER BY u.Nombre")).ToList();
    }

    public async Task<List<OpcionGiraDto>> VehiculosAsync()
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<OpcionGiraDto>("SELECT IdVehiculo AS Id, CONCAT(Placa, CASE WHEN Descripcion IS NULL THEN '' ELSE CONCAT(' - ', Descripcion) END) AS Nombre FROM Vehiculo WHERE Activo=1 ORDER BY Placa")).ToList();
    }

    public async Task CrearVehiculoAsync(CrearVehiculoGiraDto vehiculo, int idUsuario)
    {
        using var conexion = factory.CrearConexion();
        const string sql = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            INSERT INTO Vehiculo (Placa, Descripcion) VALUES (@Placa, @Descripcion);
            DECLARE @Id INT = SCOPE_IDENTITY();
            DECLARE @Detalle NVARCHAR(MAX) = (SELECT @Placa AS placa, @Descripcion AS descripcion
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES);
            INSERT INTO Auditoria (IdUsuario, Modulo, Entidad, IdEntidad, Accion, Detalle)
            VALUES (@IdUsuario, 'Giras', 'Vehiculo', @Id, 'Crear vehículo', @Detalle);
            COMMIT;
            """;
        try { await conexion.ExecuteAsync(sql, new { vehiculo.Placa, vehiculo.Descripcion, IdUsuario = idUsuario }); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new ReglaNegocioException("Ya existe un vehículo con esa placa.");
        }
    }

    public async Task<List<InstalacionPreviaGiraDto>> HistorialInstalacionesAsync(decimal latitud, decimal longitud)
    {
        using var c = factory.CrearConexion();
        const string sql = """
            SELECT IdGira, dbo.fn_CodigoGira(IdGira) AS CodigoGira, IdEquipo,
                   (SELECT e.NumeroSerie FROM dbo.Equipo e WHERE e.IdEquipo = v.IdEquipo) AS NumeroSerie,
                   NombreGira, NombreSitio, PropiedadRadifax, FechaAntecedente
            FROM dbo.vw_GiraInstalacionesPrevias v
            WHERE Latitud = @Latitud AND Longitud = @Longitud
            ORDER BY CASE WHEN IdGira IS NOT NULL THEN 0 ELSE 1 END, FechaAntecedente DESC, IdGira DESC, IdEquipo DESC
            """;
        return (await c.QueryAsync<InstalacionPreviaGiraDto>(sql, new { Latitud = latitud, Longitud = longitud })).ToList();
    }

    public async Task<int> CrearAsync(CrearGiraDto dto, int idCoordinador)
    {
        using var c = factory.CrearConexion();
        try
        {
            return await c.ExecuteScalarAsync<int>("sp_Gira_Crear", new {
                dto.Nombre, dto.Tipo, dto.FechaInicio, dto.Objetivo, dto.IdVehiculo, IdCoordinador = idCoordinador,
                Tecnicos = JsonSerializer.Serialize(dto.Tecnicos), dto.ConfirmarTecnicosOcupados,
                SitioInstalacion = dto.SitioInstalacion is null ? null : JsonSerializer.Serialize(dto.SitioInstalacion, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            }, commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex) when (ex.Number == 50001) { throw new ReglaNegocioException(ex.Message); }
        catch (SqlException ex) when (ex.Number == 50003) { throw new ConfirmacionRequeridaException(ex.Message, "TECNICO_OCUPADO"); }
        catch (SqlException ex) when (ex.Number is 50002 or 1205) { throw new ConflictoDatosException(ex.Message); }
    }
}
