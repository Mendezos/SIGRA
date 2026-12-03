using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Interfaces.InterfacesDA;

public interface IAiaDA
{
    Task<List<AiaReglaDto>> ListarReglasAsync();
    Task<List<AiaReglaVersionDto>> HistorialReglaAsync(string codigo);
    Task<AiaReglaDto> GuardarReglaAsync(string codigo, string condicion, string accion, string responsable, string parametrosJson, bool activa,
        string? observacion, int idUsuario);
    Task<ResultadoPruebaReglaDto> ProbarReglaAsync(string codigo, string? parametrosJson);

    Task<PaginaAiaHistorialDto> ConsultarHistorialAsync(FiltroAiaHistorialDto filtro);
    Task<DetalleEventoAiaDto?> ObtenerEventoAsync(long idAccion);
    /// <summary>Deja una fila en el historial del agente (por ejemplo un intento de acceso denegado).</summary>
    Task RegistrarAccionAsync(string origen, string tipoAccion, int? idUsuario, string? modulo, string? entidad, int? idEntidad,
        string? pregunta, string resultado, string? motivo);

    /// <summary>Guarda el detalle técnico de una pregunta al asistente (consulta usada, modelo, tokens, tiempo). Estado: Ok, Denegada, Ambigua, SinDatos o Error.</summary>
    Task RegistrarConsultaAsync(Guid idConversacion, int idUsuario, string estado, string? codigoConsulta, string? parametrosJson, string? proveedor,
        string? modelo, int? tokensEntrada, int? tokensSalida, int? duracionMs, string? error);

    /// <summary>Crea una sugerencia (o actualiza la pendiente con la misma clave única). Devuelve su identificador y si es nueva.</summary>
    Task<(long IdSugerencia, bool Creada)> CrearSugerenciaAsync(string tipo, string modulo, string entidad, int idEntidad, string titulo, string origen,
        string? codigoRegla, string? entrada, string? sugerencia, string? payloadJson, decimal? confianza, int? idUsuarioDestino, string? claveUnica);

    Task<PaginaAiaSugerenciasDto> ListarSugerenciasAsync(FiltroAiaSugerenciasDto filtro);
    Task<AiaSugerenciaDto?> ObtenerSugerenciaAsync(long idSugerencia);
    Task ResolverSugerenciaAsync(long idSugerencia, string nuevoEstado, int idUsuario, string? decision, string? motivo, string? valorFinalJson);
    Task RevisarSugerenciaAsync(long idSugerencia, bool aprobar, int idUsuario, string? correccion, string? observacion);

    Task<ResultadoReglaDeteccionDto> DetectarFallasAsync();
    Task<ResultadoReglaDeteccionDto> DetectarClientesAsync();
}
