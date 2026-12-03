using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Flujo;

public interface IAiaAyudasFlujo
{
    /// <summary>Ayudas ya generadas para una boleta (las más recientes primero).</summary>
    Task<ResultadoAyudasBoletaDto> ListarAsync(int idTicket, int idUsuario);

    /// <summary>
    /// Genera o actualiza las ayudas pendientes de una boleta: clasificación y resumen con Claude, y técnico sugerido y casos similares con los datos del sistema.
    /// Lo que la persona ya aceptó no se vuelve a proponer. Si Claude no está disponible, igual se generan las ayudas que no lo necesitan.
    /// </summary>
    Task<ResultadoAyudasBoletaDto> GenerarAsync(int idTicket, int idUsuario);

    /// <summary>Acepta o rechaza una ayuda. Rechazar exige el motivo. Aceptar una asignación no asigna: eso se hace con la operación de asignar de la boleta.</summary>
    Task<AiaSugerenciaDto> DecidirAsync(long idSugerencia, DecidirAiaSugerenciaDto dto, int idUsuario);
}
