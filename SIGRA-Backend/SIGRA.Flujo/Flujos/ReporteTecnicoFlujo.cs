using System.Globalization;
using System.Text.Json;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Servicios;
using SIGRA.Flujo.Servicios;

namespace SIGRA.Flujo.Flujos;

// DAR-029: reporte del dashboard técnico, a pedido o enviado cada semana.
public class ReporteTecnicoFlujo(IDashboardDA dashboard, IAlertasDA alertas, IProgramacionReporteDA programaciones, IExportacionService exportacion,
    IUsuarioDA usuarios, IRolPermisoDA permisos, INotificacionesDA notificaciones, ICorreosPendientesService correos, TimeProvider reloj) : IReporteTecnicoFlujo
{
    private const int Dashboard = 5, Tickets = 2, Alquiler = 3, Inventario = 4;
    private static readonly string[] Dias = ["lunes", "martes", "miércoles", "jueves", "viernes", "sábado", "domingo"];

    private DateTime Ahora => reloj.GetUtcNow().ToOffset(TimeSpan.FromHours(-6)).DateTime;

    private async Task<AccesoUsuario> AccesoAsync(int idUsuario)
    {
        var a = await AccesoUsuario.ObtenerAsync(usuarios, permisos, idUsuario);
        if (!a.Admin && !(a.Puede(Dashboard) && a.Puede(Tickets))) throw new AccesoDenegadoException("No tiene permiso para exportar el dashboard técnico.");
        return a;
    }

    public async Task<ArchivoExportadoDto> ExportarAsync(int? idTecnico, string? tipoServicio, DateTime? desde, DateTime? hasta, string formato, int idUsuario)
    {
        if (desde is not null && hasta is not null && desde.Value.Date > hasta.Value.Date)
            throw new ReglaNegocioException("El rango de fechas ingresado no es válido.");
        var acceso = await AccesoAsync(idUsuario);
        var d = await dashboard.ObtenerTallerAsync(idTecnico, string.IsNullOrWhiteSpace(tipoServicio) ? null : tipoServicio.Trim(), desde?.Date, hasta?.Date);
        var activas = (await alertas.ListarAsync()).Alertas.Where(a => a.IdModulo is Tickets or Alquiler or Inventario && acceso.Puede(a.IdModulo)).ToList();
        var secciones = Armar(d, activas, desde, hasta);
        var periodo = TextoPeriodo(desde, hasta, "Periodo por defecto: últimos 12 meses (carga: mes en curso)");
        return exportacion.Reporte("RADIFAX - Dashboard técnico", $"{periodo}. Generado el {Ahora:dd/MM/yyyy HH:mm}.", secciones, formato, $"dashboard-tecnico-{Ahora:yyyyMMdd-HHmm}");
    }

    private static string TextoPeriodo(DateTime? desde, DateTime? hasta, string porDefecto) =>
        desde is null && hasta is null ? porDefecto : $"Del {(desde is null ? "inicio" : desde.Value.ToString("dd/MM/yyyy"))} al {(hasta is null ? "día de hoy" : hasta.Value.ToString("dd/MM/yyyy"))}";

    private static List<SeccionReporteDto> Armar(DashboardTallerDto d, List<AlertaDto> activas, DateTime? desde, DateTime? hasta)
    {
        static string Entero(int n) => n.ToString(CultureInfo.InvariantCulture);
        static IReadOnlyList<string> Fila(params string[] v) => v;
        static string Grupo(string g) => g == "mantenimiento" ? "Mantenimiento" : g == "reparacion" ? "Reparación" : "En espera de repuesto";
        var rango = TextoPeriodo(desde, hasta, "Últimos 12 meses");
        var carga = TextoPeriodo(desde, hasta, "Mes en curso");

        var secciones = new List<SeccionReporteDto>
        {
            new() { Titulo = "Abiertas por tipo", Grafico = true, Columnas = { "Tipo", "Boletas", "Semana anterior" },
                Filas = d.Abiertas.Select(a => Fila(Grupo(a.Grupo), Entero(a.Abiertas), Entero(a.SemanaAnterior))).ToList() },
            new() { Titulo = "Alertas activas", Columnas = { "Alerta", "Detalle", "Urgencia" },
                Filas = activas.Select(a => Fila(a.Titulo, a.Detalle, a.Urgencia == 3 ? "Alta" : a.Urgencia == 2 ? "Media" : "Baja")).ToList() },
            new() { Titulo = "Cerradas por mes", Grafico = true, Columnas = { "Mes", "Cerradas", "Mismo mes año anterior" },
                Filas = d.CerradasPorMes.Select(m => Fila(m.Mes.ToString("MM/yyyy", CultureInfo.InvariantCulture), Entero(m.Cerradas), Entero(m.AnioAnterior))).ToList() },
            new() { Titulo = "Resoluciones", Grafico = true, Columnas = { "Resolución", "Boletas" },
                Filas = d.Resoluciones.GroupBy(r => r.Resolucion).OrderByDescending(g => g.Count()).Select(g => Fila(g.Key, Entero(g.Count()))).ToList() },
            new() { Titulo = "Boletas abiertas por técnico", Grafico = true, Columnas = { "Técnico", "Abiertas", "Límite" },
                Filas = d.Ranking.Select(t => Fila(t.Tecnico, Entero(t.Abiertas), Entero(t.Limite))).ToList() },
            new() { Titulo = "Carga del periodo", Columnas = { "Técnico", "Cerradas", "En curso" },
                Filas = d.Carga.Select(t => Fila(t.Tecnico, Entero(t.Cerradas), Entero(t.EnCurso))).ToList() },
            new() { Titulo = "Reparaciones abiertas", Columnas = { "Boleta", "Cliente", "Equipo", "Técnico", "Etapa", "Días" },
                Filas = d.Reparaciones.Select(r => Fila(r.NumeroBoleta.ToString(CultureInfo.InvariantCulture), r.Empresa, r.Equipo ?? "-", r.Tecnico ?? "Sin asignar", r.Etapa, Entero(r.Dias))).ToList() },
            new() { Titulo = "Solicitudes sin técnico", Columnas = { "Boleta", "Cliente", "Servicio", "Días en espera" },
                Filas = d.Solicitudes.Select(s => Fila(s.NumeroBoleta.ToString(CultureInfo.InvariantCulture), s.Empresa, s.TipoServicio, Entero(s.Dias))).ToList() },
        };

        // Primera hoja o sección: qué incluye el archivo, de qué periodo y de dónde sale cada dato.
        var fuentes = new[] { "Boletas de servicio", "Alertas del sistema", "Boletas cerradas", "Reparaciones", "Boletas y técnicos", "Boletas por técnico", "Reparaciones", "Boletas sin asignar" };
        var periodos = new[] { "Situación actual", "Situación actual", rango, rango, "Situación actual", carga, "Situación actual", "Situación actual" };
        var indice = new SeccionReporteDto
        {
            Titulo = "Datos exportados", Columnas = { "Indicador", "Periodo", "Fuente" },
            Filas = secciones.Select((s, i) => Fila(s.Titulo, periodos[i], fuentes[i])).ToList()
        };
        secciones.Insert(0, indice);
        return secciones;
    }

    public async Task<ProgramacionReporteDto?> ObtenerProgramacionAsync(int idUsuario)
    {
        await AccesoAsync(idUsuario);
        return await programaciones.ObtenerAsync(idUsuario);
    }

    public async Task<ProgramacionReporteDto> ProgramarAsync(ProgramacionReporteDto p, int idUsuario)
    {
        await AccesoAsync(idUsuario);
        p.IdUsuario = idUsuario;
        p.Formato = (p.Formato ?? "").Trim().ToLowerInvariant();
        p.Correo = (p.Correo ?? "").Trim();
        if (p.Formato is not ("pdf" or "excel")) throw new ReglaNegocioException("Seleccione PDF o Excel.");
        if (p.DiaSemana is < 1 or > 7) throw new ReglaNegocioException("Seleccione el día de envío.");
        // El reporte tiene datos internos: solo se envía a una cuenta activa de Radifax.
        var destino = p.Correo.Length == 0 ? null : await usuarios.ObtenerPorCorreoAsync(p.Correo);
        if (destino is null || !destino.Activo) throw new ReglaNegocioException("El correo debe pertenecer a una cuenta activa del sistema.");
        await programaciones.GuardarAsync(p);
        return (await programaciones.ObtenerAsync(idUsuario))!;
    }

    public async Task CancelarProgramacionAsync(int idUsuario)
    {
        await AccesoAsync(idUsuario);
        await programaciones.EliminarAsync(idUsuario);
    }

    public async Task<ResultadoEnvioDto> EnviarAhoraAsync(int idUsuario)
    {
        await AccesoAsync(idUsuario);
        var p = await programaciones.ObtenerAsync(idUsuario) ?? throw new ReglaNegocioException("Primero guarde la programación del envío.");
        var enviado = await EnviarAsync(p);
        return new ResultadoEnvioDto
        {
            Enviado = enviado,
            Mensaje = enviado ? $"El reporte se envió a {p.Correo}." : "El reporte se generó y quedó en la cola de correo para reintentarse."
        };
    }

    // Lo llama el servicio en segundo plano: envía los reportes que tocan hoy, una sola vez por día.
    public async Task<int> EnviarProgramadosAsync()
    {
        var hoy = Ahora.Date;
        var dia = ((int)hoy.DayOfWeek + 6) % 7 + 1;
        var enviados = 0;
        foreach (var p in await programaciones.PendientesAsync(dia, hoy))
        {
            try
            {
                await EnviarAsync(p);
                await programaciones.MarcarEnviadoAsync(p.IdUsuario, hoy);
                enviados++;
            }
            catch (Exception ex) when (ex is AccesoDenegadoException or ReglaNegocioException)
            {
                // La cuenta perdió el permiso: se omite sin detener los demás envíos.
            }
        }
        return enviados;
    }

    private async Task<bool> EnviarAsync(ProgramacionReporteDto p)
    {
        var hasta = Ahora.Date;
        var desde = hasta.AddDays(-6);
        var archivo = await ExportarAsync(null, null, desde, hasta, p.Formato, p.IdUsuario);
        var idCorreo = await notificaciones.EncolarCorreoAsync(new CorreoPendienteDto
        {
            Destinatario = p.Correo, Nombre = p.Correo,
            Asunto = "RADIFAX - Reporte semanal del dashboard técnico",
            Cuerpo = $"Adjuntamos el reporte técnico del {desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}. Se envía cada {Dias[p.DiaSemana - 1]}.",
            AdjuntosJson = JsonSerializer.Serialize(new[] { new AdjuntoCorreoDto { Nombre = archivo.Nombre, TipoContenido = archivo.TipoContenido, Contenido = archivo.Contenido } }, new JsonSerializerOptions(JsonSerializerDefaults.Web))
        });
        return await correos.EnviarAhoraAsync(idCorreo);
    }
}
