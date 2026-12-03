using System.Globalization;
using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Flujo.Servicios;

// AIA-003 y 004: reglas puras (sin base de datos ni Claude) con las que el asistente elige al técnico sugerido y calcula su confianza.
// Los valores son provisionales, igual que el resto de las reglas del agente: el cliente aún no definió cómo se pondera cada criterio.
public sealed record TecnicoCandidato(int IdTecnico, string Nombre, bool Disponible, string? EnGira, int BoletasAbiertas, bool CubreEspecialidad);

public sealed record AsignacionSugerida(TecnicoCandidato Tecnico, int Confianza, string Explicacion, IReadOnlyList<TecnicoCandidato> Alternativas);

public static class AiaAyudasReglas
{
    // Categorías provisionales para clasificar el problema reportado.
    public static readonly string[] Categorias =
    [
        "Batería y energía", "Antena y radiofrecuencia", "Audio (micrófono o parlante)", "Pantalla, teclado o botones",
        "Programación y software", "Daño físico o golpe", "Instalación o configuración", "Mantenimiento preventivo", "Otra",
    ];

    public const int ConfianzaBase = 95;
    public const int PenalizacionEnGira = 40;
    public const int PenalizacionSinEspecialidad = 30;
    public const int PenalizacionPorBoleta = 3;
    public const int PenalizacionMaximaPorCarga = 30;

    /// <summary>
    /// Entre los técnicos activos se prefiere, en este orden: el que cubre las especialidades de la boleta, el que no está en una gira ese día y el que
    /// tiene menos boletas abiertas (Asignada o En proceso). Devuelve null si no hay técnicos.
    /// </summary>
    public static AsignacionSugerida? ElegirTecnico(IEnumerable<IReadOnlyDictionary<string, object?>> filas, IReadOnlyCollection<string> especialidadesRequeridas, DateTime fecha)
    {
        var candidatos = filas.Select(f => Candidato(f, especialidadesRequeridas)).ToList();
        if (candidatos.Count == 0) return null;

        var ordenados = candidatos
            .OrderByDescending(c => c.CubreEspecialidad).ThenByDescending(c => c.Disponible)
            .ThenBy(c => c.BoletasAbiertas).ThenBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase).ToList();
        var elegido = ordenados[0];

        // La carga se compara con la de los técnicos disponibles ese día (si todos están en gira, con la de todos).
        var minimaCarga = (candidatos.Any(c => c.Disponible) ? candidatos.Where(c => c.Disponible) : candidatos).Min(c => c.BoletasAbiertas);
        var confianza = ConfianzaBase;
        if (!elegido.Disponible) confianza -= PenalizacionEnGira;
        if (!elegido.CubreEspecialidad) confianza -= PenalizacionSinEspecialidad;
        confianza -= Math.Min(PenalizacionMaximaPorCarga, Math.Max(0, elegido.BoletasAbiertas - minimaCarga) * PenalizacionPorBoleta);
        confianza = Math.Clamp(confianza, 0, 100);

        return new AsignacionSugerida(elegido, confianza, Explicar(elegido, especialidadesRequeridas, fecha, ordenados.Count), ordenados.Skip(1).Take(3).ToList());
    }

    private static string Explicar(TecnicoCandidato t, IReadOnlyCollection<string> requeridas, DateTime fecha, int totalTecnicos)
    {
        var dia = fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var partes = new List<string>
        {
            t.Disponible ? $"está disponible el {dia} (no está en ninguna gira)" : $"el {dia} está en la gira «{t.EnGira}», pero es la mejor opción entre los técnicos disponibles",
        };
        if (requeridas.Count > 0)
            partes.Add(t.CubreEspecialidad ? $"cubre la especialidad de la boleta ({string.Join(" y ", requeridas)})" : $"no cubre la especialidad de la boleta ({string.Join(" y ", requeridas)}) y ningún técnico con esa especialidad quedó mejor");
        partes.Add(t.BoletasAbiertas == 0 ? "no tiene boletas abiertas" : $"tiene {t.BoletasAbiertas} boleta(s) abierta(s)");
        return $"Se sugiere a {t.Nombre} porque " + string.Join(", ", partes) + $". Se compararon {totalTecnicos} técnico(s) activo(s); la decisión final es suya.";
    }

    private static TecnicoCandidato Candidato(IReadOnlyDictionary<string, object?> fila, IReadOnlyCollection<string> requeridas)
    {
        var especialidades = (Texto(fila, "Especialidades") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var cubre = requeridas.All(r => especialidades.Contains(r, StringComparer.OrdinalIgnoreCase));
        return new TecnicoCandidato(
            Convert.ToInt32(fila["IdTecnico"], CultureInfo.InvariantCulture), Texto(fila, "Tecnico") ?? "", Convert.ToBoolean(fila["Disponible"], CultureInfo.InvariantCulture),
            Texto(fila, "EnGira"), fila.TryGetValue("BoletasAbiertas", out var n) && n is not null ? Convert.ToInt32(n, CultureInfo.InvariantCulture) : 0, cubre);
    }

    private static string? Texto(IReadOnlyDictionary<string, object?> fila, string clave) => fila.TryGetValue(clave, out var v) ? v?.ToString() : null;

    /// <summary>Lleva la categoría que devolvió el modelo a una de las conocidas; si no coincide queda como "Otra".</summary>
    public static string CategoriaConocida(string? categoria) =>
        Categorias.FirstOrDefault(c => string.Equals(c, categoria?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "Otra";
}
