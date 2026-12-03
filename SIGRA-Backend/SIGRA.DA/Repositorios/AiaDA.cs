using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.DA.Repositorios;

// AIA-005 a 010: reglas, historial, avisos y sugerencias del agente. Todo pasa por procedimientos almacenados.
public class AiaDA(IConexionFactory factory) : IAiaDA
{
    // Los SP lanzan THROW 50001 cuando una regla de negocio falla (por ejemplo, un parámetro fuera de rango).
    private const int CodigoReglaNegocio = 50001;

    private static async Task<T> EjecutarAsync<T>(Func<Task<T>> accion)
    {
        try { return await accion(); }
        catch (SqlException ex) when (ex.Number == CodigoReglaNegocio) { throw new ReglaNegocioException(ex.Message); }
    }

    private static async Task EjecutarAsync(Func<Task> accion)
    {
        try { await accion(); }
        catch (SqlException ex) when (ex.Number == CodigoReglaNegocio) { throw new ReglaNegocioException(ex.Message); }
    }

    public async Task<List<AiaReglaDto>> ListarReglasAsync()
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<AiaReglaDto>("sp_AiaRegla_Listar", commandType: CommandType.StoredProcedure)).ToList();
    }

    public async Task<List<AiaReglaVersionDto>> HistorialReglaAsync(string codigo)
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<AiaReglaVersionDto>("sp_AiaRegla_Historial", new { Codigo = codigo }, commandType: CommandType.StoredProcedure)).ToList();
    }

    public Task<AiaReglaDto> GuardarReglaAsync(string codigo, string condicion, string accion, string responsable, string parametrosJson, bool activa,
        string? observacion, int idUsuario) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            return await c.QueryFirstAsync<AiaReglaDto>("sp_AiaRegla_Guardar", new
            {
                Codigo = codigo, Condicion = condicion, Accion = accion, ResponsableEscalamiento = responsable,
                ParametrosJson = parametrosJson, Activa = activa, IdUsuario = idUsuario, Observacion = observacion,
            }, commandType: CommandType.StoredProcedure);
        });

    public Task<ResultadoPruebaReglaDto> ProbarReglaAsync(string codigo, string? parametrosJson) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            using var r = await c.QueryMultipleAsync("sp_AiaRegla_Probar", new { Codigo = codigo, ParametrosJson = parametrosJson },
                commandType: CommandType.StoredProcedure);
            var resultado = await r.ReadFirstAsync<ResultadoPruebaReglaDto>();
            resultado.Muestra = (await r.ReadAsync<MuestraPruebaReglaDto>()).ToList();
            return resultado;
        });

    // Cada fila del historial trae el total y la página que aplicó el procedimiento (la página se ajusta si pidieron una que no existe).
    private sealed class FilaHistorial : EventoAiaDto
    {
        public int Total { get; set; }
        public int Pagina { get; set; }
    }

    private sealed class FilaSugerencia : AiaSugerenciaDto
    {
        public int Total { get; set; }
        public int Pagina { get; set; }
    }

    public Task<PaginaAiaHistorialDto> ConsultarHistorialAsync(FiltroAiaHistorialDto f) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            var filas = (await c.QueryAsync<FilaHistorial>("sp_AiaAccion_Consultar", new
            {
                f.IdUsuario, f.Modulo, f.TipoAccion, f.Origen, f.Resultado, f.ConfianzaMin, f.ConfianzaMax,
                Desde = f.Desde?.Date, Hasta = f.Hasta?.Date, f.Pagina, f.TamanoPagina,
            }, commandType: CommandType.StoredProcedure)).ToList();
            return new PaginaAiaHistorialDto
            {
                Total = filas.FirstOrDefault()?.Total ?? 0,
                Pagina = filas.FirstOrDefault()?.Pagina ?? 1,
                TamanoPagina = f.TamanoPagina,
                Items = filas.Cast<EventoAiaDto>().ToList(),
            };
        });

    public Task<DetalleEventoAiaDto?> ObtenerEventoAsync(long idAccion) =>
        EjecutarAsync<DetalleEventoAiaDto?>(async () =>
        {
            using var c = factory.CrearConexion();
            return await c.QueryFirstOrDefaultAsync<DetalleEventoAiaDto>("sp_AiaAccion_Detalle", new { IdAccion = idAccion },
                commandType: CommandType.StoredProcedure);
        });

    public Task RegistrarAccionAsync(string origen, string tipoAccion, int? idUsuario, string? modulo, string? entidad, int? idEntidad,
        string? pregunta, string resultado, string? motivo) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            await c.ExecuteAsync("sp_AiaAccion_Registrar", new
            {
                Origen = origen, TipoAccion = tipoAccion, IdUsuario = idUsuario, Modulo = modulo, Entidad = entidad, IdEntidad = idEntidad,
                Pregunta = pregunta, Resultado = resultado, Motivo = motivo,
            }, commandType: CommandType.StoredProcedure);
        });

    public Task RegistrarConsultaAsync(Guid idConversacion, int idUsuario, string estado, string? codigoConsulta, string? parametrosJson, string? proveedor,
        string? modelo, int? tokensEntrada, int? tokensSalida, int? duracionMs, string? error) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            await c.ExecuteAsync("sp_AiaConsulta_Registrar", new
            {
                IdConversacion = idConversacion, IdUsuario = idUsuario, Estado = estado, CodigoConsulta = codigoConsulta, ParametrosJson = parametrosJson,
                Proveedor = proveedor, Modelo = modelo, TokensEntrada = tokensEntrada, TokensSalida = tokensSalida, DuracionMs = duracionMs, Error = error,
            }, commandType: CommandType.StoredProcedure);
        });

    public Task<(long IdSugerencia, bool Creada)> CrearSugerenciaAsync(string tipo, string modulo, string entidad, int idEntidad, string titulo, string origen,
        string? codigoRegla, string? entrada, string? sugerencia, string? payloadJson, decimal? confianza, int? idUsuarioDestino, string? claveUnica) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            var p = new DynamicParameters(new
            {
                Tipo = tipo, Modulo = modulo, Entidad = entidad, IdEntidad = idEntidad, Titulo = titulo, Origen = origen, CodigoRegla = codigoRegla,
                Entrada = entrada, Sugerencia = sugerencia, PayloadJson = payloadJson, Confianza = confianza, IdUsuarioDestino = idUsuarioDestino, ClaveUnica = claveUnica,
            });
            p.Add("IdSugerencia", dbType: DbType.Int64, direction: ParameterDirection.Output);
            p.Add("Creada", dbType: DbType.Boolean, direction: ParameterDirection.Output);
            await c.ExecuteAsync("sp_AiaSugerencia_Crear", p, commandType: CommandType.StoredProcedure);
            return (p.Get<long?>("IdSugerencia") ?? 0, p.Get<bool?>("Creada") ?? false);
        });

    public Task<PaginaAiaSugerenciasDto> ListarSugerenciasAsync(FiltroAiaSugerenciasDto f) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            var filas = (await c.QueryAsync<FilaSugerencia>("sp_AiaSugerencia_Listar", new
            {
                f.Estado, f.Tipo, f.Modulo, f.Entidad, f.IdEntidad, f.IdUsuarioDestino, f.RevisionEstado, f.SoloParaRevisar, f.Pagina, f.TamanoPagina,
            }, commandType: CommandType.StoredProcedure)).ToList();
            return new PaginaAiaSugerenciasDto
            {
                Total = filas.FirstOrDefault()?.Total ?? 0,
                Pagina = filas.FirstOrDefault()?.Pagina ?? 1,
                TamanoPagina = f.TamanoPagina,
                Items = filas.Cast<AiaSugerenciaDto>().ToList(),
            };
        });

    public Task<AiaSugerenciaDto?> ObtenerSugerenciaAsync(long idSugerencia) =>
        EjecutarAsync<AiaSugerenciaDto?>(async () =>
        {
            using var c = factory.CrearConexion();
            return await c.QueryFirstOrDefaultAsync<AiaSugerenciaDto>("sp_AiaSugerencia_Obtener", new { IdSugerencia = idSugerencia },
                commandType: CommandType.StoredProcedure);
        });

    public Task ResolverSugerenciaAsync(long idSugerencia, string nuevoEstado, int idUsuario, string? decision, string? motivo, string? valorFinalJson) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            await c.ExecuteAsync("sp_AiaSugerencia_Resolver", new
            {
                IdSugerencia = idSugerencia, NuevoEstado = nuevoEstado, IdUsuario = idUsuario, Decision = decision,
                MotivoDecision = motivo, ValorFinalJson = valorFinalJson,
            }, commandType: CommandType.StoredProcedure);
        });

    public Task RevisarSugerenciaAsync(long idSugerencia, bool aprobar, int idUsuario, string? correccion, string? observacion) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            await c.ExecuteAsync("sp_AiaSugerencia_Revisar", new
            {
                IdSugerencia = idSugerencia, Aprobar = aprobar, IdUsuario = idUsuario, Correccion = correccion, Observacion = observacion,
            }, commandType: CommandType.StoredProcedure);
        });

    public Task<ResultadoReglaDeteccionDto> DetectarFallasAsync() => DetectarAsync("sp_AiaFallas_Detectar");

    public Task<ResultadoReglaDeteccionDto> DetectarClientesAsync() => DetectarAsync("sp_AiaClienteAnomalias_Detectar");

    private Task<ResultadoReglaDeteccionDto> DetectarAsync(string procedimiento) =>
        EjecutarAsync(async () =>
        {
            using var c = factory.CrearConexion();
            return await c.QueryFirstAsync<ResultadoReglaDeteccionDto>(procedimiento, commandType: CommandType.StoredProcedure);
        });
}
