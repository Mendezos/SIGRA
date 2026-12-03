namespace SIGRA.Abstracciones.Servicios;

// Conexión con el modelo de lenguaje del asistente (hoy Claude). El resto del sistema solo conoce este contrato, así que cambiar de
// proveedor o de modelo no toca el chatbot ni las ayudas en boletas.
public interface IModeloIA
{
    /// <summary>Indica si hay llave configurada. No comprueba que la llave sea válida.</summary>
    bool Configurado { get; }

    /// <summary>Nombre del modelo que se usará para el uso indicado ("chat" o "ayudas").</summary>
    string NombreModelo(string uso);

    /// <exception cref="SIGRA.Abstracciones.Excepciones.ModeloIANoDisponibleException">Sin llave, sin saldo, límite de uso, caída o tiempo agotado.</exception>
    Task<RespuestaModeloIA> ConsultarAsync(SolicitudModeloIA solicitud, CancellationToken cancelacion = default);
}

public static class TiposBloqueModeloIA
{
    public const string Texto = "texto";
    public const string UsoHerramienta = "uso_herramienta";
    public const string ResultadoHerramienta = "resultado_herramienta";
}

/// <summary>Un trozo de un mensaje: texto, una herramienta que el modelo quiere usar, o el resultado de esa herramienta.</summary>
public sealed record BloqueModeloIA(string Tipo, string? Texto = null, string? Id = null, string? Nombre = null, string? ArgumentosJson = null, bool EsError = false)
{
    public static BloqueModeloIA DeTexto(string texto) => new(TiposBloqueModeloIA.Texto, Texto: texto);
    public static BloqueModeloIA DeUso(string id, string nombre, string argumentosJson) =>
        new(TiposBloqueModeloIA.UsoHerramienta, Id: id, Nombre: nombre, ArgumentosJson: argumentosJson);
    public static BloqueModeloIA DeResultado(string idUso, string contenido, bool esError = false) =>
        new(TiposBloqueModeloIA.ResultadoHerramienta, Texto: contenido, Id: idUso, EsError: esError);
}

public sealed record MensajeModeloIA(string Rol, IReadOnlyList<BloqueModeloIA> Bloques)
{
    public static MensajeModeloIA DelUsuario(string texto) => new("user", new[] { BloqueModeloIA.DeTexto(texto) });
    public static MensajeModeloIA DelUsuario(IReadOnlyList<BloqueModeloIA> bloques) => new("user", bloques);
    public static MensajeModeloIA DelAsistente(IReadOnlyList<BloqueModeloIA> bloques) => new("assistant", bloques);
}

/// <summary>Herramienta que el modelo puede pedir usar. EsquemaJson es un JSON Schema del objeto de argumentos.</summary>
public sealed record HerramientaModeloIA(string Nombre, string Descripcion, string EsquemaJson);

public sealed class SolicitudModeloIA
{
    public string Uso { get; init; } = "chat";
    public string Sistema { get; init; } = "";
    public IReadOnlyList<MensajeModeloIA> Mensajes { get; init; } = Array.Empty<MensajeModeloIA>();
    public IReadOnlyList<HerramientaModeloIA> Herramientas { get; init; } = Array.Empty<HerramientaModeloIA>();
    public int MaxTokens { get; init; } = 1024;
    /// <summary>Obliga al modelo a usar alguna herramienta (por ejemplo, para devolver una clasificación en un formato fijo).</summary>
    public bool ExigirHerramienta { get; init; }
}

public sealed class RespuestaModeloIA
{
    public IReadOnlyList<BloqueModeloIA> Bloques { get; init; } = Array.Empty<BloqueModeloIA>();
    public string Texto => string.Concat(Bloques.Where(b => b.Tipo == TiposBloqueModeloIA.Texto).Select(b => b.Texto));
    public IReadOnlyList<BloqueModeloIA> UsosHerramienta => Bloques.Where(b => b.Tipo == TiposBloqueModeloIA.UsoHerramienta).ToList();
    public string Modelo { get; init; } = "";
    public string MotivoParada { get; init; } = "";
    public int TokensEntrada { get; init; }
    public int TokensSalida { get; init; }
    public long Milisegundos { get; init; }
}
