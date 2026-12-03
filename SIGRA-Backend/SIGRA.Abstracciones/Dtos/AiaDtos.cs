namespace SIGRA.Abstracciones.Dtos;

// AIA-005 a 010: reglas configurables del agente, avisos y sugerencias, revisión del administrador e historial.

public class AiaReglaDto
{
    public int IdRegla { get; set; }
    public string Codigo { get; set; } = "";
    public string? IdHistoria { get; set; }
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public string Condicion { get; set; } = "";
    public string Accion { get; set; } = "";
    public string ResponsableEscalamiento { get; set; } = "";
    public string ParametrosJson { get; set; } = "{}";
    public bool Activa { get; set; }
    public int Version { get; set; }
    public DateTime FechaModificacion { get; set; }
    public int? IdUsuarioModifico { get; set; }
    public string? UsuarioModifico { get; set; }
}

public class AiaReglaVersionDto
{
    public int IdVersion { get; set; }
    public int Version { get; set; }
    public string Condicion { get; set; } = "";
    public string Accion { get; set; } = "";
    public string ResponsableEscalamiento { get; set; } = "";
    public string ParametrosJson { get; set; } = "{}";
    public bool Activa { get; set; }
    public string? Observacion { get; set; }
    public DateTime Fecha { get; set; }
    public int? IdUsuario { get; set; }
    public string? Usuario { get; set; }
}

// Usuario activo que se puede elegir como responsable de escalamiento de una regla.
public class AiaUsuarioOpcionDto
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = "";
    public string Rol { get; set; } = "";
}

public class GuardarAiaReglaDto
{
    public string? Condicion { get; set; }
    public string? Accion { get; set; }
    public string? ResponsableEscalamiento { get; set; }
    public string? ParametrosJson { get; set; }
    public bool? Activa { get; set; }
    public string? Observacion { get; set; }
}

public class ProbarAiaReglaDto
{
    /// <summary>Valores a simular. Si viene vacío se prueba con los valores vigentes de la regla.</summary>
    public string? ParametrosJson { get; set; }
}

public class MuestraPruebaReglaDto
{
    public string Elemento { get; set; } = "";
    public int Valor { get; set; }
    public int? ValorActual { get; set; }
}

public class ResultadoPruebaReglaDto
{
    public string Codigo { get; set; } = "";
    public int Evaluados { get; set; }
    public int Detectados { get; set; }
    public string Descripcion { get; set; } = "";
    public List<MuestraPruebaReglaDto> Muestra { get; set; } = new();
}

public class FiltroAiaHistorialDto
{
    public int? IdUsuario { get; set; }
    public string? Modulo { get; set; }
    public string? TipoAccion { get; set; }
    public string? Origen { get; set; }
    public string? Resultado { get; set; }
    public decimal? ConfianzaMin { get; set; }
    public decimal? ConfianzaMax { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = 20;
}

public class EventoAiaDto
{
    public long IdAccion { get; set; }
    public DateTime Fecha { get; set; }
    public int? IdUsuario { get; set; }
    public string? Usuario { get; set; }
    public string? Modulo { get; set; }
    public string Origen { get; set; } = "";
    public string TipoAccion { get; set; } = "";
    public string? Entidad { get; set; }
    public int? IdEntidad { get; set; }
    public int? IdRegla { get; set; }
    public string? CodigoRegla { get; set; }
    public long? IdSugerencia { get; set; }
    public string? Pregunta { get; set; }
    public string? RespuestaResumen { get; set; }
    public decimal? Confianza { get; set; }
    public string Resultado { get; set; } = "";
    public string? Motivo { get; set; }
    public bool RequiereAprobacion { get; set; }
    public int? IdUsuarioEscalamiento { get; set; }
    public string? ResponsableEscalamiento { get; set; }
}

public class PaginaAiaHistorialDto
{
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int TamanoPagina { get; set; }
    public List<EventoAiaDto> Items { get; set; } = new();
}

public class DetalleEventoAiaDto : EventoAiaDto
{
    public string? NombreRegla { get; set; }
    public string? CondicionRegla { get; set; }
    public string? AccionRegla { get; set; }
    public int? VersionRegla { get; set; }
    public string? TipoSugerencia { get; set; }
    public string? EstadoSugerencia { get; set; }
    public string? RevisionEstado { get; set; }
    public string? Respuesta { get; set; }
    public string? DatosJson { get; set; }
}

public class AiaSugerenciaDto
{
    public long IdSugerencia { get; set; }
    public string Tipo { get; set; } = "";
    public string Modulo { get; set; } = "";
    public string Origen { get; set; } = "";
    public string Entidad { get; set; } = "";
    public int IdEntidad { get; set; }
    public string Titulo { get; set; } = "";
    public string? Entrada { get; set; }
    public string? Sugerencia { get; set; }
    public string? PayloadJson { get; set; }
    public decimal? Confianza { get; set; }
    public string Estado { get; set; } = "";
    public int? IdUsuarioDestino { get; set; }
    public string? UsuarioDestino { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaActualizacion { get; set; }
    public string? Decision { get; set; }
    public string? ValorFinalJson { get; set; }
    public string? MotivoDecision { get; set; }
    public int? IdUsuarioDecision { get; set; }
    public string? UsuarioDecision { get; set; }
    public DateTime? FechaDecision { get; set; }
    public string RevisionEstado { get; set; } = "";
    public string? RevisionCorreccion { get; set; }
    public string? RevisionObservacion { get; set; }
    public int? IdUsuarioRevision { get; set; }
    public DateTime? FechaRevision { get; set; }
    public int? IdRegla { get; set; }
    public string? CodigoRegla { get; set; }
}

public class FiltroAiaSugerenciasDto
{
    public string? Estado { get; set; }
    public string? Tipo { get; set; }
    public string? Modulo { get; set; }
    public string? Entidad { get; set; }
    public int? IdEntidad { get; set; }
    public int? IdUsuarioDestino { get; set; }
    public string? RevisionEstado { get; set; }
    public bool SoloParaRevisar { get; set; }
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = 20;
}

public class PaginaAiaSugerenciasDto
{
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int TamanoPagina { get; set; }
    public List<AiaSugerenciaDto> Items { get; set; } = new();
}

public class DecidirAiaSugerenciaDto
{
    /// <summary>Aceptada o Rechazada para sugerencias; Atendida o Rechazada para avisos.</summary>
    public string? Estado { get; set; }
    /// <summary>En una falla repetida: ContinuarServicio, SolicitarBaja o RevisionEspecial.</summary>
    public string? Decision { get; set; }
    public string? Motivo { get; set; }
    public string? ValorFinalJson { get; set; }
}

public class RevisarAiaSugerenciaDto
{
    public bool? Aprobar { get; set; }
    public string? Correccion { get; set; }
    public string? Observacion { get; set; }
}

public class ResultadoReglaDeteccionDto
{
    public int Candidatos { get; set; }
    public int Nuevos { get; set; }
    public bool ReglaActiva { get; set; }
}

public class ResultadoDeteccionAiaDto
{
    public ResultadoReglaDeteccionDto? Fallas { get; set; }
    public ResultadoReglaDeteccionDto? Clientes { get; set; }
    public List<string> Errores { get; set; } = new();
}
