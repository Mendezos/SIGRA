using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Servicios;

namespace SIGRA.Abstracciones.Flujo;

public interface IAiaConsultasFlujo
{
    /// <summary>Consultas del catálogo que el usuario puede usar según el permiso de lectura de su rol, listas para ofrecerlas al modelo.</summary>
    Task<List<HerramientaModeloIA>> HerramientasDisponiblesAsync(int idUsuario);

    /// <summary>
    /// Ejecuta una consulta del catálogo en nombre del usuario: comprueba que sea una consulta conocida, que su rol pueda leer el módulo,
    /// valida los argumentos, aplica el alcance del rol y deja la acción en el historial del agente.
    /// </summary>
    Task<ResultadoConsultaAiaDto> EjecutarAsync(string codigo, string? argumentosJson, int idUsuario, string origen = "Modelo", string? pregunta = null);
}
