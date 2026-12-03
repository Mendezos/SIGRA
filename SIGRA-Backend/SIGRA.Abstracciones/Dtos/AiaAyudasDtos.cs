namespace SIGRA.Abstracciones.Dtos;

// AIA-002, 003 y 004: ayudas del asistente en una boleta (clasificación, técnico sugerido, resumen y casos similares). El asistente solo propone:
// aplicar la propuesta (por ejemplo asignar al técnico) lo hace una persona desde el módulo de boletas.
public class ResultadoAyudasBoletaDto
{
    public List<AiaSugerenciaDto> Sugerencias { get; set; } = new();
    /// <summary>Lo que no se pudo generar y por qué (por ejemplo, Claude sin saldo). Las demás ayudas se generan igual.</summary>
    public List<string> Avisos { get; set; } = new();
    /// <summary>Confianza mínima de la regla CLASIFICACION_TICKET: por debajo, la clasificación o la asignación queda para revisión del administrador.</summary>
    public int UmbralConfianza { get; set; } = 70;
}
