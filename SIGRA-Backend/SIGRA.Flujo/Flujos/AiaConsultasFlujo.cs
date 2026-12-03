using System.Globalization;
using System.Text.Json;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Servicios;
using SIGRA.Flujo.Servicios;

namespace SIGRA.Flujo.Flujos;

// AIA-001: ejecuta las consultas de solo lectura del catálogo en nombre de un usuario. Toda ejecución, permitida o denegada, queda en el
// historial del agente. El modelo nunca llega a la base de datos por otro camino que este.
public class AiaConsultasFlujo(IAiaConsultaDA da, IAiaDA aia, IUsuarioDA usuarios, IRolPermisoDA permisos) : IAiaConsultasFlujo
{
    private const int MaxMotivo = 480;

    private sealed record Actor(int IdUsuario, string Rol, Dictionary<int, PermisoModuloDto> Permisos);

    private static bool EsRol(string rol, string esperado) =>
        string.Compare(rol, esperado, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;

    private static bool EsVendedor(string rol) =>
        rol.Contains("Vendedor", StringComparison.OrdinalIgnoreCase) || rol.Contains("Ejecutivo", StringComparison.OrdinalIgnoreCase);

    // Solo empleados: una cuenta de cliente no usa el asistente.
    private async Task<Actor?> ActorAsync(int idUsuario)
    {
        var u = await usuarios.ObtenerPorIdAsync(idUsuario);
        if (u is null || !u.Activo || u.IdCliente is not null) return null;
        var mapa = (await permisos.ObtenerPorRolAsync(u.IdRol)).ToDictionary(p => p.IdModulo);
        return new Actor(idUsuario, u.NombreRol ?? "", mapa);
    }

    private static bool PuedeLeer(Actor a, ConsultaAia c) => a.Permisos.TryGetValue(c.IdModulo, out var p) && p.Lectura;

    public async Task<List<HerramientaModeloIA>> HerramientasDisponiblesAsync(int idUsuario)
    {
        var actor = await ActorAsync(idUsuario);
        if (actor is null) return [];
        return CatalogoConsultasAia.Consultas.Where(c => PuedeLeer(actor, c))
            .Select(c => new HerramientaModeloIA(c.Codigo, c.Descripcion, CatalogoConsultasAia.EsquemaJson(c))).ToList();
    }

    private static string Recortado(string t) => t.Length <= MaxMotivo ? t : t[..MaxMotivo];

    public async Task<ResultadoConsultaAiaDto> EjecutarAsync(string codigo, string? argumentosJson, int idUsuario, string origen = "Modelo", string? pregunta = null)
    {
        var consulta = CatalogoConsultasAia.Buscar(codigo);
        if (consulta is null)
        {
            await aia.RegistrarAccionAsync(origen, "Consulta", idUsuario, "IA", null, null, pregunta, "Denegado",
                Recortado($"Consulta fuera del catálogo: {codigo}"));
            throw new ReglaNegocioException("Esa consulta no está disponible en el asistente.");
        }

        var actor = await ActorAsync(idUsuario);
        if (actor is null || !PuedeLeer(actor, consulta))
        {
            await aia.RegistrarAccionAsync(origen, "AccesoDenegado", idUsuario, "IA", null, null, pregunta, "Denegado",
                Recortado($"Intentó consultar {consulta.Codigo} sin permiso de lectura sobre el módulo."));
            throw new AccesoDenegadoException("No tiene permiso para consultar esa información.");
        }

        Dictionary<string, object?> parametros;
        try { parametros = CatalogoConsultasAia.Validar(consulta, argumentosJson); }
        catch (ValidacionException ex)
        {
            await aia.RegistrarAccionAsync(origen, "Consulta", idUsuario, "IA", null, null, pregunta, "Error", Recortado($"{consulta.Codigo}: {ex.Message}"));
            throw;
        }

        // Alcance según el rol: aunque el rol pueda leer el módulo, el técnico solo ve sus boletas y el vendedor solo sus clientes.
        if (consulta.Alcance == AlcanceConsultaAia.TecnicoPropio && EsRol(actor.Rol, "Técnico"))
            parametros[CatalogoConsultasAia.ParametroAlcanceTecnico] = actor.IdUsuario;
        if (consulta.Alcance == AlcanceConsultaAia.VendedorPropio && EsVendedor(actor.Rol))
            parametros[CatalogoConsultasAia.ParametroAlcanceVendedor] = actor.IdUsuario;

        List<Dictionary<string, object?>> filas;
        try { filas = await da.EjecutarAsync(consulta.Procedimiento, parametros); }
        catch (ReglaNegocioException ex)
        {
            await aia.RegistrarAccionAsync(origen, "Consulta", idUsuario, "IA", null, null, pregunta, "Error", Recortado($"{consulta.Codigo}: {ex.Message}"));
            throw;
        }

        var resultado = new ResultadoConsultaAiaDto { Codigo = consulta.Codigo, Filas = filas };
        // Los procedimientos con límite traen TotalCoincidencias en cada fila; se pasa al resultado y se quita de las filas.
        if (filas.Count > 0 && filas[0].TryGetValue("TotalCoincidencias", out var total) && total is not null)
            resultado.TotalCoincidencias = Convert.ToInt32(total, CultureInfo.InvariantCulture);
        else resultado.TotalCoincidencias = filas.Count;
        foreach (var f in filas) f.Remove("TotalCoincidencias");
        resultado.Truncado = resultado.TotalCoincidencias > filas.Count;
        resultado.Estado = filas.Count == 0 ? "SinDatos" : "Exitoso";

        await aia.RegistrarAccionAsync(origen, "Consulta", idUsuario, "IA", null, null, pregunta, resultado.Estado,
            Recortado($"{consulta.Codigo} {ResumenArgumentos(argumentosJson)} → {filas.Count} de {resultado.TotalCoincidencias} filas"));
        return resultado;
    }

    private static string ResumenArgumentos(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return "{}";
        try { return JsonSerializer.Serialize(JsonSerializer.Deserialize<JsonElement>(json)); } catch { return "{}"; }
    }
}
