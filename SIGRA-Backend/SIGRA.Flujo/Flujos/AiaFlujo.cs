using System.Text.Json;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.Flujo.Flujos;

// AIA-005 a 010. El administrador configura las reglas, revisa lo que sugiere el agente y consulta su historial.
// Los avisos (fallas repetidas, clientes con muchos reportes) los ve y resuelve cada responsable según su permiso sobre el módulo del aviso.
public class AiaFlujo(IAiaDA da, IUsuarioDA usuarios, IRolPermisoDA permisos) : IAiaFlujo
{
    private const string RolAdministrador = "Administrador del sistema";
    private const int ModuloTickets = 2, ModuloClientes = 10;
    private static readonly string[] EstadosSugerencia = { "Aceptada", "Rechazada" };
    private static readonly string[] EstadosAviso = { "Atendida", "Rechazada" };
    private static readonly string[] DecisionesFalla = { "ContinuarServicio", "SolicitarBaja", "RevisionEspecial" };

    private static string? Normalizar(string? t) => string.IsNullOrWhiteSpace(t) ? null : t.Trim();

    private async Task<(int IdRol, string NombreRol, bool Admin)> UsuarioAsync(int idUsuario)
    {
        var u = await usuarios.ObtenerPorIdAsync(idUsuario) ?? throw new AccesoDenegadoException("La cuenta ya no está activa.");
        return (u.IdRol, u.NombreRol ?? "", string.Equals(u.NombreRol, RolAdministrador, StringComparison.OrdinalIgnoreCase));
    }

    private async Task ValidarAdministradorAsync(int idUsuario, string accion)
    {
        var u = await UsuarioAsync(idUsuario);
        if (u.Admin) return;
        // Un intento de un usuario sin permiso queda en el historial del agente.
        await da.RegistrarAccionAsync("Usuario", "AccesoDenegado", idUsuario, "IA", null, null, null, "Denegado", $"Intentó {accion} sin ser administrador.");
        throw new AccesoDenegadoException($"Solo el administrador puede {accion}.");
    }

    // Módulo cuyo permiso gobierna un aviso: fallas repetidas -> boletas; anomalías de cliente -> clientes.
    private static int ModuloDe(string tipo) => tipo == "ClienteAnomalias" ? ModuloClientes : ModuloTickets;

    private static bool EsVendedor(string rol) =>
        rol.Contains("Vendedor", StringComparison.OrdinalIgnoreCase) || rol.Contains("Ejecutivo", StringComparison.OrdinalIgnoreCase);

    // ----- Reglas (AIA-008) -----

    public async Task<List<AiaReglaDto>> ListarReglasAsync(int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "consultar las reglas del agente");
        return await da.ListarReglasAsync();
    }

    // Usuarios activos de la empresa (no clientes) para elegir al responsable de escalamiento de una regla.
    public async Task<List<AiaUsuarioOpcionDto>> ListarUsuariosResponsablesAsync(int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "consultar los usuarios responsables");
        return (await usuarios.ListarAsync())
            .Where(u => u.Activo && u.IdCliente == null)
            .OrderBy(u => u.Nombre, StringComparer.CurrentCultureIgnoreCase)
            .Select(u => new AiaUsuarioOpcionDto { IdUsuario = u.IdUsuario, Nombre = u.Nombre, Rol = u.NombreRol ?? "" })
            .ToList();
    }

    public async Task<List<AiaReglaVersionDto>> HistorialReglaAsync(string codigo, int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "consultar el historial de una regla");
        return await da.HistorialReglaAsync(CodigoValido(codigo));
    }

    private static string CodigoValido(string? codigo)
    {
        var c = Normalizar(codigo);
        if (c is null || c.Length > 50) throw new ReglaNegocioException("El código de la regla no es válido.");
        return c.ToUpperInvariant();
    }

    private static string? JsonValido(string? json)
    {
        var j = Normalizar(json);
        if (j is null) return null;
        try
        {
            using var doc = JsonDocument.Parse(j);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException();
        }
        catch (JsonException)
        {
            throw new ReglaNegocioException("Los parámetros de la regla no tienen un formato válido.");
        }
        return j;
    }

    public async Task<AiaReglaDto> GuardarReglaAsync(string codigo, GuardarAiaReglaDto dto, int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "modificar las reglas del agente");
        codigo = CodigoValido(codigo);
        var actual = (await da.ListarReglasAsync()).FirstOrDefault(r => r.Codigo == codigo)
            ?? throw new ReglaNegocioException("La regla indicada no existe.");

        var condicion = Normalizar(dto.Condicion) ?? actual.Condicion;
        var accion = Normalizar(dto.Accion) ?? actual.Accion;
        var responsable = Normalizar(dto.ResponsableEscalamiento) ?? actual.ResponsableEscalamiento;
        var observacion = Normalizar(dto.Observacion);
        if (condicion.Length > 500 || accion.Length > 500) throw new ReglaNegocioException("La condición y la acción no pueden superar los 500 caracteres.");
        if (responsable.Length > 100) throw new ReglaNegocioException("El responsable de escalamiento no puede superar los 100 caracteres.");
        if (observacion is { Length: > 300 }) throw new ReglaNegocioException("La observación no puede superar los 300 caracteres.");

        // Los parámetros no enviados conservan su valor; los enviados los valida además el procedimiento almacenado (rangos por regla).
        var parametros = JsonValido(dto.ParametrosJson) ?? actual.ParametrosJson;
        return await da.GuardarReglaAsync(codigo, condicion, accion, responsable, parametros, dto.Activa ?? actual.Activa, observacion, idUsuario);
    }

    public async Task<ResultadoPruebaReglaDto> ProbarReglaAsync(string codigo, ProbarAiaReglaDto dto, int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "probar las reglas del agente");
        return await da.ProbarReglaAsync(CodigoValido(codigo), JsonValido(dto.ParametrosJson));
    }

    // ----- Historial (AIA-010) -----

    public async Task<PaginaAiaHistorialDto> ConsultarHistorialAsync(FiltroAiaHistorialDto f, int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "consultar el historial del agente");
        if (f.Desde is not null && f.Hasta is not null && f.Desde.Value.Date > f.Hasta.Value.Date)
            throw new ReglaNegocioException("La fecha inicial no puede ser posterior a la final. Corrija el rango de fechas.");
        if (f.ConfianzaMin is not null && f.ConfianzaMax is not null && f.ConfianzaMin > f.ConfianzaMax)
            throw new ReglaNegocioException("La confianza mínima no puede ser mayor que la máxima.");
        return await da.ConsultarHistorialAsync(new FiltroAiaHistorialDto
        {
            IdUsuario = f.IdUsuario, Modulo = Normalizar(f.Modulo), TipoAccion = Normalizar(f.TipoAccion), Origen = Normalizar(f.Origen),
            Resultado = Normalizar(f.Resultado), ConfianzaMin = f.ConfianzaMin, ConfianzaMax = f.ConfianzaMax, Desde = f.Desde, Hasta = f.Hasta,
            Pagina = Math.Max(1, f.Pagina), TamanoPagina = Math.Clamp(f.TamanoPagina, 1, 100),
        });
    }

    public async Task<DetalleEventoAiaDto> ObtenerEventoAsync(long idAccion, int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "consultar el historial del agente");
        return await da.ObtenerEventoAsync(idAccion) ?? throw new ReglaNegocioException("El evento indicado no existe.");
    }

    // ----- Revisión del administrador (AIA-009) -----

    public async Task<PaginaAiaSugerenciasDto> ListarParaRevisarAsync(FiltroAiaSugerenciasDto f, int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "revisar las sugerencias del agente");
        return await da.ListarSugerenciasAsync(Normalizado(f, soloParaRevisar: f.RevisionEstado is null));
    }

    public async Task<AiaSugerenciaDto> RevisarAsync(long idSugerencia, RevisarAiaSugerenciaDto dto, int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "revisar las sugerencias del agente");
        if (dto.Aprobar is null) throw new ValidacionException("Indique si aprueba o rechaza la sugerencia.", new List<string> { "Decisión" });
        var observacion = Normalizar(dto.Observacion);
        var correccion = Normalizar(dto.Correccion);
        if (observacion is { Length: > 500 } || correccion is { Length: > 1000 })
            throw new ReglaNegocioException("La observación (500) o la corrección (1000) superan el largo permitido.");
        if (dto.Aprobar == false && observacion is null && correccion is null)
            throw new ValidacionException("Explique el motivo del rechazo o escriba la corrección.", new List<string> { "Observación" });

        _ = await da.ObtenerSugerenciaAsync(idSugerencia) ?? throw new ReglaNegocioException("La sugerencia indicada no existe.");
        await da.RevisarSugerenciaAsync(idSugerencia, dto.Aprobar.Value, idUsuario, correccion, observacion);
        return await da.ObtenerSugerenciaAsync(idSugerencia) ?? throw new ReglaNegocioException("La sugerencia indicada no existe.");
    }

    // ----- Avisos para los responsables (AIA-005 y 007) -----

    private static FiltroAiaSugerenciasDto Normalizado(FiltroAiaSugerenciasDto f, bool soloParaRevisar) => new()
    {
        Estado = Normalizar(f.Estado), Tipo = Normalizar(f.Tipo), Modulo = Normalizar(f.Modulo), Entidad = Normalizar(f.Entidad),
        IdEntidad = f.IdEntidad, IdUsuarioDestino = f.IdUsuarioDestino, RevisionEstado = Normalizar(f.RevisionEstado),
        SoloParaRevisar = soloParaRevisar,
        Pagina = Math.Max(1, f.Pagina), TamanoPagina = Math.Clamp(f.TamanoPagina, 1, 100),
    };

    private async Task<Dictionary<int, PermisoModuloDto>> PermisosAsync(int idRol) =>
        (await permisos.ObtenerPorRolAsync(idRol)).ToDictionary(p => p.IdModulo);

    private static bool Lee(Dictionary<int, PermisoModuloDto> m, int modulo) => m.TryGetValue(modulo, out var p) && p.Lectura;
    private static bool Resuelve(Dictionary<int, PermisoModuloDto> m, int modulo) =>
        m.TryGetValue(modulo, out var p) && p.Lectura && (p.Escritura || p.Edicion);

    // Un aviso de cliente asignado a un vendedor solo lo ve ese vendedor; los demás roles con acceso al módulo ven todos.
    private static bool Visible(AiaSugerenciaDto s, bool admin, string rol, int idUsuario, Dictionary<int, PermisoModuloDto> m)
    {
        if (s.Tipo is not ("FallaRepetida" or "ClienteAnomalias")) return admin;
        if (admin) return true;
        if (!Lee(m, ModuloDe(s.Tipo))) return false;
        return !(s.Tipo == "ClienteAnomalias" && EsVendedor(rol) && s.IdUsuarioDestino != idUsuario);
    }

    public async Task<PaginaAiaSugerenciasDto> ListarAvisosAsync(FiltroAiaSugerenciasDto f, int idUsuario)
    {
        var u = await UsuarioAsync(idUsuario);
        var mapa = u.Admin ? new Dictionary<int, PermisoModuloDto>() : await PermisosAsync(u.IdRol);
        var tipos = new[] { "FallaRepetida", "ClienteAnomalias" };
        var tipo = Normalizar(f.Tipo);
        if (tipo is not null && !tipos.Contains(tipo)) throw new ReglaNegocioException("El tipo de aviso indicado no es válido.");

        var visibles = new List<AiaSugerenciaDto>();
        foreach (var t in tipo is null ? tipos : new[] { tipo })
        {
            if (!u.Admin && !Lee(mapa, ModuloDe(t))) continue;
            var filtro = Normalizado(f, false);
            filtro.Tipo = t;
            filtro.Pagina = 1;
            filtro.TamanoPagina = 100;
            // Se recorren las páginas necesarias; el volumen de avisos pendientes es bajo (uno por serie o cliente).
            while (true)
            {
                var pag = await da.ListarSugerenciasAsync(filtro);
                visibles.AddRange(pag.Items.Where(s => Visible(s, u.Admin, u.NombreRol, idUsuario, mapa)));
                if (filtro.Pagina * filtro.TamanoPagina >= pag.Total) break;
                filtro.Pagina++;
            }
        }

        visibles = visibles.OrderByDescending(s => s.FechaCreacion).ToList();
        var pagina = Math.Max(1, f.Pagina);
        var tamano = Math.Clamp(f.TamanoPagina, 1, 100);
        return new PaginaAiaSugerenciasDto
        {
            Total = visibles.Count, Pagina = pagina, TamanoPagina = tamano,
            Items = visibles.Skip((pagina - 1) * tamano).Take(tamano).ToList(),
        };
    }

    public async Task<AiaSugerenciaDto> DecidirAsync(long idSugerencia, DecidirAiaSugerenciaDto dto, int idUsuario)
    {
        var u = await UsuarioAsync(idUsuario);
        var s = await da.ObtenerSugerenciaAsync(idSugerencia) ?? throw new ReglaNegocioException("El aviso indicado no existe.");
        var mapa = u.Admin ? new Dictionary<int, PermisoModuloDto>() : await PermisosAsync(u.IdRol);
        if (!Visible(s, u.Admin, u.NombreRol, idUsuario, mapa))
            throw new AccesoDenegadoException("No tiene permiso para atender ese aviso.");
        if (!u.Admin && !Resuelve(mapa, ModuloDe(s.Tipo)))
            throw new AccesoDenegadoException("Su rol solo puede consultar este aviso, no resolverlo.");
        if (s.Estado != "Pendiente") throw new ReglaNegocioException("El aviso ya fue resuelto.");

        var estado = Normalizar(dto.Estado);
        var validos = s.Tipo is "FallaRepetida" or "ClienteAnomalias" ? EstadosAviso : EstadosSugerencia;
        if (estado is null || !validos.Contains(estado))
            throw new ReglaNegocioException($"El estado debe ser {string.Join(" o ", validos)}.");

        var decision = Normalizar(dto.Decision);
        var motivo = Normalizar(dto.Motivo);
        if (motivo is { Length: > 500 }) throw new ReglaNegocioException("El motivo no puede superar los 500 caracteres.");
        if (s.Tipo == "FallaRepetida")
        {
            if (estado == "Atendida" && (decision is null || !DecisionesFalla.Contains(decision)))
                throw new ValidacionException("Elija qué se decide con el equipo: continuar el servicio, solicitar la baja o una revisión especial.",
                    new List<string> { "Decisión" });
        }
        else decision = null;
        if (estado == "Rechazada" && motivo is null)
            throw new ValidacionException("Escriba el motivo por el que descarta el aviso.", new List<string> { "Motivo" });

        await da.ResolverSugerenciaAsync(idSugerencia, estado, idUsuario, decision, motivo, JsonValido(dto.ValorFinalJson));
        return await da.ObtenerSugerenciaAsync(idSugerencia) ?? throw new ReglaNegocioException("El aviso indicado no existe.");
    }

    // ----- Detección automática -----

    public async Task<ResultadoDeteccionAiaDto> EjecutarDeteccionesAsync()
    {
        var r = new ResultadoDeteccionAiaDto();
        // Cada detección es independiente: si una falla la otra se ejecuta igual y el error queda en el resultado.
        try { r.Fallas = await da.DetectarFallasAsync(); }
        catch (Exception ex) when (ex is not OperationCanceledException) { r.Errores.Add($"Fallas repetidas: {ex.Message}"); }
        try { r.Clientes = await da.DetectarClientesAsync(); }
        catch (Exception ex) when (ex is not OperationCanceledException) { r.Errores.Add($"Clientes con muchos reportes: {ex.Message}"); }
        return r;
    }

    public async Task<ResultadoDeteccionAiaDto> EjecutarDeteccionesManualAsync(int idUsuario)
    {
        await ValidarAdministradorAsync(idUsuario, "ejecutar las detecciones del agente");
        return await EjecutarDeteccionesAsync();
    }
}
