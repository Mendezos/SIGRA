using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Servicios;
using SIGRA.Flujo.Servicios;

namespace SIGRA.Flujo.Flujos;

// DAR-005 a 007, 009 a 012 y 015: informes generados en el servidor, según el rol y los permisos de cada módulo.
public class InformesFlujo(IInformesDA da, IExportacionService exportacion, IUsuarioDA usuarios, IRolPermisoDA permisos, TimeProvider reloj) : IInformesFlujo
{
    private const string Gerente = "Gerente", Coordinador = "Coordinador técnico", Tecnico = "Técnico", Vendedor = "Vendedor / Ejecutivo de cuenta";

    // SinFuturo: informes de hechos ya ocurridos, donde una fecha futura es un rango inválido (DAR-007).
    private record Informe(string Clave, string Nombre, int[] Modulos, string[] Roles, bool Periodo, string SinDatos, bool Serie = false, bool SinFuturo = false);

    // El administrador ve todos menos los personales de cada técnico.
    private static readonly Informe[] Catalogo =
    [
        new("contratos-vencer", "Contratos por vencer", [7, 3], [Gerente, Vendedor], true, "No hay contratos que venzan en ese período."),
        new("facturacion", "Servicios facturados", [7], [Gerente, Vendedor], true, "No hay facturas emitidas en ese período."),
        new("bitacora-tickets", "Bitácora de tickets", [2], [Gerente, Coordinador], true, "No hay boletas ingresadas en ese período."),
        new("mis-tickets", "Mis tickets asignados", [2], [Tecnico], true, "No tiene boletas asignadas en ese período."),
        new("carga-tecnicos", "Carga de trabajo por técnico", [2], [Gerente, Coordinador], true, "No hay boletas en ese período."),
        new("valorizacion", "Valorización de inventario", [4], [Gerente], false, "No hay información de inventario disponible para generar el reporte"),
        new("fallas", "Equipos más propensos a fallas", [4], [Gerente, Coordinador], true, "No hay reparaciones registradas en ese período."),
        new("historial-equipo", "Historial de un equipo", [4], [Tecnico, Coordinador], false, "El equipo no tiene actividades registradas.", true),
        new("baterias", "Cambios de batería", [3, 4], [Tecnico, Coordinador, Vendedor], true, "No se registraron cambios de batería en el periodo seleccionado", SinFuturo: true),
        new("baterias-proximas", "Baterías próximas a vencer", [3, 4], [Tecnico, Coordinador, Vendedor], false, "No hay baterías próximas a vencer."),
        new("frecuencias-vencer", "Frecuencias próximas a vencer (6 meses)", [11], [Gerente, Vendedor], false, "No hay frecuencias próximas a vencer en el periodo seleccionado"),
        new("frecuencias-vencidas", "Frecuencias vencidas sin renovación", [11], [Gerente, Vendedor], false, "No hay frecuencias vencidas sin renovación."),
        new("giras-historial", "Historial de giras realizadas", [8], [Gerente, Coordinador], true, "No hay giras realizadas en ese período."),
        new("giras-productividad", "Productividad de giras por técnico", [8], [Gerente, Coordinador], true, "No hay técnicos para el informe."),
        new("giras-cobertura", "Cobertura de visitas por cliente", [8], [Gerente, Coordinador], false, "No hay clientes activos."),
        new("giras-cumplimiento", "Giras planificadas contra ejecutadas", [8], [Gerente, Coordinador], true, "No hay giras planificadas en ese período."),
        new("prospectos", "Seguimiento de prospectos", [9], [Gerente, Vendedor], true, "No hay prospectos ingresados en ese período."),
    ];

    private async Task<List<Informe>> PermitidosAsync(int idUsuario)
    {
        var a = await AccesoUsuario.ObtenerAsync(usuarios, permisos, idUsuario);
        return Catalogo.Where(i => a.Admin ? i.Clave != "mis-tickets" : i.Roles.Contains(a.Rol) && a.Puede(i.Modulos)).ToList();
    }

    public async Task<List<TipoInformeDto>> TiposAsync(int idUsuario) =>
        (await PermitidosAsync(idUsuario)).Select(i => new TipoInformeDto { Clave = i.Clave, Nombre = i.Nombre, RequierePeriodo = i.Periodo, RequiereSerie = i.Serie }).ToList();

    public async Task<TablaInformeDto> VerAsync(SolicitudInformeDto solicitud, int idUsuario) => (await PrepararAsync(solicitud, idUsuario)).Tabla;

    public async Task<ArchivoExportadoDto> GenerarAsync(SolicitudInformeDto solicitud, int idUsuario)
    {
        var formato = (solicitud.Formato ?? "").Trim().ToLowerInvariant();
        if (formato is not ("pdf" or "excel")) throw new ReglaNegocioException("Seleccione PDF o Excel.");
        var (informe, tabla) = await PrepararAsync(solicitud, idUsuario);
        var hoy = reloj.GetUtcNow().ToOffset(TimeSpan.FromHours(-6));
        var archivo = exportacion.Tabla($"RADIFAX - {tabla.Titulo} - {tabla.Periodo}", tabla.Columnas, tabla.Filas, formato, $"{informe.Clave}-{hoy:yyyyMMdd-HHmm}");
        await da.GuardarAsync(idUsuario, informe.Clave, informe.Nombre, tabla.Periodo, formato == "pdf" ? "PDF" : "Excel", archivo);
        return archivo;
    }

    private async Task<(Informe Informe, TablaInformeDto Tabla)> PrepararAsync(SolicitudInformeDto solicitud, int idUsuario)
    {
        var informe = (await PermitidosAsync(idUsuario)).FirstOrDefault(i => i.Clave == solicitud.Clave)
            ?? throw new AccesoDenegadoException("Su rol no tiene acceso a ese informe.");
        var hoy = reloj.GetUtcNow().ToOffset(TimeSpan.FromHours(-6));
        var serie = solicitud.NumeroSerie?.Trim();
        if (informe.Periodo)
        {
            if (solicitud.Desde is null || solicitud.Hasta is null)
                throw new ValidacionException("Indique el período del informe: fecha desde y fecha hasta.", new List<string> { "Período" });
            if (solicitud.Desde > solicitud.Hasta || (informe.SinFuturo && solicitud.Hasta > DateOnly.FromDateTime(hoy.DateTime)))
                throw new ReglaNegocioException("El rango de fechas ingresado no es válido");
        }
        if (informe.Serie)
        {
            if (string.IsNullOrEmpty(serie)) throw new ValidacionException("Indique el número de serie del equipo.", new List<string> { "Número de serie" });
            if (!await da.ExisteEquipoAsync(serie)) throw new ReglaNegocioException("No se encontró ningún equipo con ese número de serie");
        }

        var desde = informe.Periodo ? solicitud.Desde : null;
        var hasta = informe.Periodo ? solicitud.Hasta : null;
        var cliente = informe.Clave == "baterias-proximas" && !string.IsNullOrWhiteSpace(solicitud.Cliente) ? solicitud.Cliente.Trim() : null;
        var tabla = await da.ConsultarAsync(informe.Clave, desde, hasta, serie, idUsuario, cliente);
        if (tabla.Filas.Count == 0) throw new ReglaNegocioException(informe.SinDatos);

        tabla.Titulo = informe.Nombre;
        tabla.Periodo = informe.Periodo ? $"{desde:dd/MM/yyyy} a {hasta:dd/MM/yyyy}"
            : informe.Serie ? "Equipo " + serie : "Al " + hoy.ToString("dd/MM/yyyy") + (cliente is null ? "" : " - " + cliente);
        return (informe, tabla);
    }

    public Task<List<InformeGeneradoDto>> ListarAsync(int idUsuario) => da.ListarAsync(idUsuario);

    public async Task<ArchivoExportadoDto> DescargarAsync(int idInforme, int idUsuario) =>
        await da.ObtenerArchivoAsync(idInforme, idUsuario) ?? throw new ReglaNegocioException("El informe no existe o no fue generado por su usuario.");
}
