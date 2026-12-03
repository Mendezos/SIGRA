using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Flujo;

public interface IAiaFlujo
{
    // AIA-008: reglas configurables (leer: módulo 6; cambiar: administrador)
    Task<List<AiaReglaDto>> ListarReglasAsync(int idUsuario);
    Task<List<AiaReglaVersionDto>> HistorialReglaAsync(string codigo, int idUsuario);
    Task<List<AiaUsuarioOpcionDto>> ListarUsuariosResponsablesAsync(int idUsuario);
    Task<AiaReglaDto> GuardarReglaAsync(string codigo, GuardarAiaReglaDto dto, int idUsuario);
    Task<ResultadoPruebaReglaDto> ProbarReglaAsync(string codigo, ProbarAiaReglaDto dto, int idUsuario);

    // AIA-010: historial del agente
    Task<PaginaAiaHistorialDto> ConsultarHistorialAsync(FiltroAiaHistorialDto filtro, int idUsuario);
    Task<DetalleEventoAiaDto> ObtenerEventoAsync(long idAccion, int idUsuario);

    // AIA-009: revisión del administrador
    Task<PaginaAiaSugerenciasDto> ListarParaRevisarAsync(FiltroAiaSugerenciasDto filtro, int idUsuario);
    Task<AiaSugerenciaDto> RevisarAsync(long idSugerencia, RevisarAiaSugerenciaDto dto, int idUsuario);

    // AIA-005 y 007: avisos para cada responsable, según su permiso sobre el módulo del aviso
    Task<PaginaAiaSugerenciasDto> ListarAvisosAsync(FiltroAiaSugerenciasDto filtro, int idUsuario);
    Task<AiaSugerenciaDto> DecidirAsync(long idSugerencia, DecidirAiaSugerenciaDto dto, int idUsuario);

    // Detección automática (fallas repetidas y clientes con muchos reportes)
    Task<ResultadoDeteccionAiaDto> EjecutarDeteccionesAsync();
    Task<ResultadoDeteccionAiaDto> EjecutarDeteccionesManualAsync(int idUsuario);
}
