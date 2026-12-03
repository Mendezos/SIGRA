using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using SIGRA.Abstracciones.Excepciones;

namespace SIGRA.Flujo.Servicios;

public enum TipoParametroAia { Texto, Entero, Fecha, Booleano, Opcion }

/// <summary>Limita lo que ve cada rol aunque tenga permiso de lectura: el técnico solo sus boletas, el vendedor solo sus clientes.</summary>
public enum AlcanceConsultaAia { Ninguno, TecnicoPropio, VendedorPropio }

public sealed record ParametroConsultaAia(string Nombre, TipoParametroAia Tipo, string Descripcion, bool Requerido = false,
    string[]? Opciones = null, long Minimo = 1, long Maximo = 100)
{
    /// <summary>Nombre del parámetro del procedimiento almacenado: el mismo nombre con la primera letra en mayúscula.</summary>
    public string NombreSp => char.ToUpperInvariant(Nombre[0]) + Nombre[1..];
}

public sealed record ConsultaAia(string Codigo, string Descripcion, int IdModulo, string Procedimiento,
    IReadOnlyList<ParametroConsultaAia> Parametros, AlcanceConsultaAia Alcance = AlcanceConsultaAia.Ninguno);

// AIA-001: catálogo CERRADO de consultas de solo lectura que el asistente puede ejecutar. El modelo solo elige una consulta de esta lista y
// sus argumentos; nunca escribe SQL. Cada consulta fija su procedimiento almacenado, el módulo cuyo permiso de lectura exige y su alcance.
// Para agregar una consulta: crear el procedimiento sp_AiaLectura_*, registrarlo en el .sqlproj y agregarla aquí.
public static class CatalogoConsultasAia
{
    public const int ModuloBoletas = 2, ModuloInventario = 4, ModuloGiras = 8, ModuloClientes = 10;
    public const string ParametroAlcanceTecnico = "IdTecnicoAlcance", ParametroAlcanceVendedor = "IdVendedorAlcance";
    private const int MaxCaracteresArgumentos = 2000;

    private static readonly string[] EstadosBoleta = ["Creada", "Asignada", "En proceso", "Cerrada", "Cancelada"];
    private static readonly string[] EstadosEquipo = ["Disponible", "Alquilado", "En mantenimiento", "En reparación", "En garantía", "Dado de baja"];
    private static readonly string[] Especialidades = ["Radios", "Repetidoras"];

    private static ParametroConsultaAia Texto(string n, string d, bool req = false, long max = 100) => new(n, TipoParametroAia.Texto, d, req, Maximo: max);
    private static ParametroConsultaAia Entero(string n, string d, long min, long max, bool req = false) => new(n, TipoParametroAia.Entero, d, req, Minimo: min, Maximo: max);
    private static ParametroConsultaAia Fecha(string n, string d, bool req = false) => new(n, TipoParametroAia.Fecha, d, req);
    private static ParametroConsultaAia Bool(string n, string d) => new(n, TipoParametroAia.Booleano, d);
    private static ParametroConsultaAia Opcion(string n, string d, string[] ops) => new(n, TipoParametroAia.Opcion, d, Opciones: ops);

    public static readonly IReadOnlyList<ConsultaAia> Consultas =
    [
        new("buscar_boletas",
            "Busca boletas de servicio técnico. Sirve para preguntas como boletas abiertas, de un cliente, de una serie, sin técnico o de un período. Devuelve hasta 50 boletas.",
            ModuloBoletas, "sp_AiaLectura_Boletas",
            [
                Texto("texto", "Parte del nombre de la empresa, número de boleta o número de serie."),
                new ParametroConsultaAia("estado", TipoParametroAia.Opcion, "Estado exacto de la boleta.", Opciones: EstadosBoleta),
                Bool("soloAbiertas", "Solo boletas abiertas (Creada, Asignada o En proceso)."),
                Bool("soloSinTecnico", "Solo boletas que nadie ha tomado."),
                Fecha("desde", "Recibidas desde esta fecha."),
                Fecha("hasta", "Recibidas hasta esta fecha."),
                Entero("maximo", "Cuántas boletas devolver (1 a 50, por omisión 20).", 1, 50),
            ], AlcanceConsultaAia.TecnicoPropio),

        new("detalle_boleta",
            "Muestra el detalle de una boleta de servicio técnico a partir de su número: cliente, estado, técnico, fechas, equipos y problema reportado.",
            ModuloBoletas, "sp_AiaLectura_BoletaDetalle",
            [Entero("numeroBoleta", "Número de la boleta.", 1, 9_999_999_999, req: true)], AlcanceConsultaAia.TecnicoPropio),

        new("historial_equipo",
            "Lista las boletas en las que aparece un equipo (por número de serie) y cuántas cuentan como falla (reparación o garantía) en el período.",
            ModuloBoletas, "sp_AiaLectura_EquipoFallas",
            [
                Texto("numeroSerie", "Número de serie exacto del equipo.", req: true, max: 50),
                Entero("dias", "Cuántos días hacia atrás revisar (1 a 3650, por omisión 365).", 1, 3650),
            ], AlcanceConsultaAia.TecnicoPropio),

        new("buscar_equipos",
            "Busca equipos del inventario por serie, marca o modelo y/o por estado. Muestra estado, propietario y ubicación; no muestra costos.",
            ModuloInventario, "sp_AiaLectura_Equipo",
            [
                Texto("texto", "Parte de la serie, marca o modelo."),
                new ParametroConsultaAia("estado", TipoParametroAia.Opcion, "Estado exacto del equipo.", Opciones: EstadosEquipo),
                Entero("maximo", "Cuántos equipos devolver (1 a 50, por omisión 20).", 1, 50),
            ]),

        new("resumen_inventario",
            "Cuenta cuántos equipos y unidades hay en el inventario por estado.",
            ModuloInventario, "sp_AiaLectura_InventarioResumen", []),

        new("giras_del_dia",
            "Lista las giras (no canceladas) que cubren una fecha, con coordinador, técnicos y cantidad de clientes.",
            ModuloGiras, "sp_AiaLectura_Giras",
            [Fecha("fecha", "Fecha a consultar.", req: true)]),

        new("tecnicos_disponibles",
            "Muestra los técnicos y si están disponibles en una fecha (no están en una gira ese día), con su cantidad de boletas abiertas. Los disponibles con menos carga salen primero.",
            ModuloBoletas, "sp_AiaLectura_TecnicosDisponibles",
            [
                Fecha("fecha", "Fecha a revisar.", req: true),
                Opcion("especialidad", "Solo técnicos con esta especialidad.", Especialidades),
            ]),

        new("buscar_cliente",
            "Busca clientes por nombre de empresa y muestra sector, flota, vendedor y cuántas boletas tienen (totales, abiertas y de los últimos 30 días). No muestra datos de contacto.",
            ModuloClientes, "sp_AiaLectura_Cliente",
            [
                Texto("texto", "Parte del nombre de la empresa.", req: true),
                Entero("maximo", "Cuántos clientes devolver (1 a 30, por omisión 10).", 1, 30),
            ], AlcanceConsultaAia.VendedorPropio),
    ];

    public static ConsultaAia? Buscar(string? codigo) =>
        Consultas.FirstOrDefault(c => string.Equals(c.Codigo, codigo?.Trim(), StringComparison.Ordinal));

    /// <summary>JSON Schema de los argumentos de una consulta, en el formato que espera la API de Claude.</summary>
    public static string EsquemaJson(ConsultaAia consulta)
    {
        var propiedades = new JsonObject();
        foreach (var p in consulta.Parametros)
        {
            var nodo = new JsonObject();
            switch (p.Tipo)
            {
                case TipoParametroAia.Entero:
                    nodo["type"] = "integer"; nodo["minimum"] = p.Minimo; nodo["maximum"] = p.Maximo; nodo["description"] = p.Descripcion;
                    break;
                case TipoParametroAia.Booleano:
                    nodo["type"] = "boolean"; nodo["description"] = p.Descripcion;
                    break;
                case TipoParametroAia.Fecha:
                    nodo["type"] = "string"; nodo["description"] = p.Descripcion + " Formato AAAA-MM-DD.";
                    break;
                case TipoParametroAia.Opcion:
                    nodo["type"] = "string"; nodo["description"] = p.Descripcion;
                    nodo["enum"] = new JsonArray(p.Opciones!.Select(o => (JsonNode?)JsonValue.Create(o)).ToArray());
                    break;
                default:
                    nodo["type"] = "string"; nodo["maxLength"] = p.Maximo; nodo["description"] = p.Descripcion;
                    break;
            }
            propiedades[p.Nombre] = nodo;
        }
        var esquema = new JsonObject { ["type"] = "object", ["properties"] = propiedades, ["additionalProperties"] = false };
        var requeridos = consulta.Parametros.Where(p => p.Requerido).Select(p => (JsonNode?)JsonValue.Create(p.Nombre)).ToArray();
        if (requeridos.Length > 0) esquema["required"] = new JsonArray(requeridos);
        return esquema.ToJsonString();
    }

    /// <summary>
    /// Valida los argumentos que mandó el modelo (o el usuario) contra la definición de la consulta y los convierte a los tipos del
    /// procedimiento. Rechaza argumentos desconocidos, tipos distintos, valores fuera de rango y opciones que no existen.
    /// Devuelve los nombres de parámetro del procedimiento (primera letra en mayúscula).
    /// </summary>
    public static Dictionary<string, object?> Validar(ConsultaAia consulta, string? argumentosJson)
    {
        var errores = new List<string>();
        var resultado = new Dictionary<string, object?>();
        JsonElement objeto;

        if (string.IsNullOrWhiteSpace(argumentosJson)) argumentosJson = "{}";
        if (argumentosJson.Length > MaxCaracteresArgumentos) throw Error("Los argumentos de la consulta son demasiado largos.");
        try
        {
            using var doc = JsonDocument.Parse(argumentosJson);
            objeto = doc.RootElement.Clone();
        }
        catch (JsonException) { throw Error("Los argumentos de la consulta no tienen un formato válido."); }
        if (objeto.ValueKind != JsonValueKind.Object) throw Error("Los argumentos de la consulta deben ser un objeto.");

        var conocidos = consulta.Parametros.ToDictionary(p => p.Nombre, StringComparer.Ordinal);
        foreach (var propiedad in objeto.EnumerateObject())
            if (!conocidos.ContainsKey(propiedad.Name)) errores.Add($"El argumento «{Recortar(propiedad.Name)}» no existe en esta consulta.");

        foreach (var p in consulta.Parametros)
        {
            if (!objeto.TryGetProperty(p.Nombre, out var valor) || valor.ValueKind == JsonValueKind.Null)
            {
                if (p.Requerido) errores.Add($"Falta el argumento «{p.Nombre}».");
                continue;
            }
            try { resultado[p.NombreSp] = Convertir(p, valor); }
            catch (FormatException ex) { errores.Add(ex.Message); }
        }

        if (errores.Count > 0) throw new ValidacionException(errores[0], errores);
        return resultado;
    }

    private static object? Convertir(ParametroConsultaAia p, JsonElement v)
    {
        switch (p.Tipo)
        {
            case TipoParametroAia.Texto:
            {
                if (v.ValueKind != JsonValueKind.String) throw new FormatException($"«{p.Nombre}» debe ser texto.");
                var t = v.GetString()!.Trim();
                if (t.Length == 0) return null;
                if (t.Length > p.Maximo) throw new FormatException($"«{p.Nombre}» no puede pasar de {p.Maximo} caracteres.");
                if (t.Any(char.IsControl)) throw new FormatException($"«{p.Nombre}» tiene caracteres no permitidos.");
                return t;
            }
            case TipoParametroAia.Entero:
            {
                long n;
                if (v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out n)) { }
                else if (v.ValueKind == JsonValueKind.String && long.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) { }
                else throw new FormatException($"«{p.Nombre}» debe ser un número entero.");
                if (n < p.Minimo || n > p.Maximo) throw new FormatException($"«{p.Nombre}» debe estar entre {p.Minimo} y {p.Maximo}.");
                return n;
            }
            case TipoParametroAia.Fecha:
            {
                if (v.ValueKind != JsonValueKind.String
                    || !DateTime.TryParseExact(v.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f))
                    throw new FormatException($"«{p.Nombre}» debe ser una fecha con formato AAAA-MM-DD.");
                return f.Date;
            }
            case TipoParametroAia.Booleano:
            {
                if (v.ValueKind is JsonValueKind.True or JsonValueKind.False) return v.GetBoolean();
                throw new FormatException($"«{p.Nombre}» debe ser verdadero o falso.");
            }
            default:
            {
                if (v.ValueKind != JsonValueKind.String) throw new FormatException($"«{p.Nombre}» debe ser texto.");
                var t = v.GetString()!.Trim();
                if (t.Length == 0) return null;
                var canonica = p.Opciones!.FirstOrDefault(o => Igual(o, t));
                return canonica ?? throw new FormatException($"«{p.Nombre}» debe ser una de estas opciones: {string.Join(", ", p.Opciones!)}.");
            }
        }
    }

    // Compara sin importar mayúsculas ni tildes, porque el modelo puede escribir "Reparacion" por "Reparación".
    private static bool Igual(string a, string b) =>
        string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;

    private static string Recortar(string t) => t.Length <= 40 ? t : t[..40] + "…";
    private static ValidacionException Error(string mensaje) => new(mensaje, [mensaje]);
}
