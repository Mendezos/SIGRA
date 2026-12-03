namespace SIGRA.Abstracciones.Dtos;

// AIA-001: resultado de una consulta de solo lectura del catálogo del asistente.
public class ResultadoConsultaAiaDto
{
    public string Codigo { get; set; } = "";
    /// <summary>Exitoso o SinDatos.</summary>
    public string Estado { get; set; } = "Exitoso";
    public int TotalCoincidencias { get; set; }
    /// <summary>Verdadero si hay más coincidencias que filas devueltas.</summary>
    public bool Truncado { get; set; }
    public List<Dictionary<string, object?>> Filas { get; set; } = new();
}

// AIA-001 y 011: conversación con el asistente. El servidor no guarda la conversación: el cliente manda las últimas preguntas y respuestas
// (solo texto) y el servidor las trata como contexto no confiable, igual que la pregunta nueva.
public class MensajeChatAiaDto
{
    /// <summary>"usuario" o "asistente".</summary>
    public string Rol { get; set; } = "usuario";
    public string Texto { get; set; } = "";
}

public class SolicitudChatAiaDto
{
    public Guid? IdConversacion { get; set; }
    public string Mensaje { get; set; } = "";
    public List<MensajeChatAiaDto> Historial { get; set; } = new();
}

public class RespuestaChatAiaDto
{
    public Guid IdConversacion { get; set; }
    public string Respuesta { get; set; } = "";
    /// <summary>Ok, SinDatos, Ambigua (el asistente pide precisar) o Denegada (fuera de alcance o sin permiso).</summary>
    public string Estado { get; set; } = "Ok";
    /// <summary>Consultas del catálogo que se usaron para responder.</summary>
    public List<string> Consultas { get; set; } = new();
}

// Resultado de "Probar conexión con Claude" (módulo 6, solo administrador).
public class ResultadoPruebaModeloDto
{
    public bool Disponible { get; set; }
    public string Modelo { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public long Milisegundos { get; set; }
    public int TokensEntrada { get; set; }
    public int TokensSalida { get; set; }
}
