using System.IO.Compression;
using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Modelos;
using SIGRA.Abstracciones.Servicios;
using SIGRA.Flujo.Flujos;
using SIGRA.Flujo.Servicios;

namespace SIGRA.Pruebas;

// DAR-029: exportación del dashboard técnico y envío semanal.
public class ReporteTecnicoFlujoPruebas
{
    private const int Coordinador = 2, Vendedor = 3;
    private readonly IDashboardDA _dashboard = Substitute.For<IDashboardDA>();
    private readonly IAlertasDA _alertas = Substitute.For<IAlertasDA>();
    private readonly IProgramacionReporteDA _programaciones = Substitute.For<IProgramacionReporteDA>();
    private readonly IUsuarioDA _usuarios = Substitute.For<IUsuarioDA>();
    private readonly IRolPermisoDA _permisos = Substitute.For<IRolPermisoDA>();
    private readonly INotificacionesDA _notificaciones = Substitute.For<INotificacionesDA>();
    private readonly ICorreosPendientesService _correos = Substitute.For<ICorreosPendientesService>();
    private readonly ReporteTecnicoFlujo _flujo;

    public ReporteTecnicoFlujoPruebas()
    {
        _usuarios.ObtenerPorIdAsync(Coordinador).Returns(new UsuarioModel { IdUsuario = Coordinador, IdRol = 2, NombreRol = "Coordinador técnico", Activo = true });
        _usuarios.ObtenerPorIdAsync(Vendedor).Returns(new UsuarioModel { IdUsuario = Vendedor, IdRol = 3, NombreRol = "Vendedor / Ejecutivo de cuenta", Activo = true });
        _usuarios.ObtenerPorCorreoAsync("gerencia@radifax.test").Returns(new UsuarioModel { IdUsuario = 9, Activo = true, Correo = "gerencia@radifax.test" });
        _permisos.ObtenerPorRolAsync(2).Returns(new List<PermisoModuloDto> { new() { IdModulo = 5, Lectura = true }, new() { IdModulo = 2, Lectura = true } });
        _permisos.ObtenerPorRolAsync(3).Returns(new List<PermisoModuloDto> { new() { IdModulo = 5, Lectura = true } });
        _dashboard.ObtenerTallerAsync(default, default, default, default).ReturnsForAnyArgs(new DashboardTallerDto
        {
            Abiertas = { new AbiertasPorTipoDto { Grupo = "reparacion", Abiertas = 3, SemanaAnterior = 1 } },
        });
        _alertas.ListarAsync().Returns(new ListadoAlertasDto { Alertas = { new AlertaDto { IdModulo = 2, Titulo = "Boleta #1", Urgencia = 3 } } });
        _flujo = new ReporteTecnicoFlujo(_dashboard, _alertas, _programaciones, new ExportacionService(), _usuarios, _permisos, _notificaciones, _correos, TimeProvider.System);
    }

    [Fact]
    public async Task El_excel_trae_la_hoja_de_datos_exportados_y_el_detalle()
    {
        var archivo = await _flujo.ExportarAsync(null, null, new DateTime(2026, 9, 1), new DateTime(2026, 11, 30), "excel", Coordinador);

        using var zip = new ZipArchive(new MemoryStream(archivo.Contenido));
        using var libro = new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());
        var xml = libro.ReadToEnd();
        Assert.Contains("Datos exportados", xml);
        Assert.Contains("Alertas activas", xml);
        Assert.Equal(9, zip.Entries.Count(e => e.FullName.StartsWith("xl/worksheets/")));
    }

    [Fact]
    public async Task El_rango_elegido_llega_a_la_consulta_y_no_puede_estar_invertido()
    {
        await _flujo.ExportarAsync(null, null, new DateTime(2026, 9, 1), new DateTime(2026, 11, 30), "pdf", Coordinador);

        await _dashboard.Received(1).ObtenerTallerAsync(null, null, new DateTime(2026, 9, 1), new DateTime(2026, 11, 30));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.ExportarAsync(null, null, new DateTime(2026, 2, 1), new DateTime(2026, 1, 1), "pdf", Coordinador));
    }

    [Fact]
    public async Task Sin_acceso_a_las_boletas_no_se_exporta()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.ExportarAsync(null, null, null, null, "pdf", Vendedor));
    }

    [Fact]
    public async Task Solo_se_programa_el_envio_a_cuentas_del_sistema()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.ProgramarAsync(new ProgramacionReporteDto { Correo = "externo@example.com" }, Coordinador));
        await _programaciones.DidNotReceiveWithAnyArgs().GuardarAsync(default!);

        _programaciones.ObtenerAsync(Coordinador).Returns(new ProgramacionReporteDto { IdUsuario = Coordinador });
        await _flujo.ProgramarAsync(new ProgramacionReporteDto { Correo = "gerencia@radifax.test", DiaSemana = 5 }, Coordinador);

        await _programaciones.Received(1).GuardarAsync(Arg.Is<ProgramacionReporteDto>(p => p.IdUsuario == Coordinador && p.DiaSemana == 5));
    }

    [Fact]
    public async Task El_envio_programado_adjunta_el_reporte_y_queda_marcado()
    {
        _programaciones.PendientesAsync(default, default).ReturnsForAnyArgs(new List<ProgramacionReporteDto>
        {
            new() { IdUsuario = Coordinador, Formato = "pdf", DiaSemana = 1, Correo = "gerencia@radifax.test" },
        });

        var enviados = await _flujo.EnviarProgramadosAsync();

        Assert.Equal(1, enviados);
        await _notificaciones.Received(1).EncolarCorreoAsync(Arg.Is<CorreoPendienteDto>(c => c.Destinatario == "gerencia@radifax.test" && c.AdjuntosJson!.Contains("dashboard-tecnico")));
        await _programaciones.ReceivedWithAnyArgs(1).MarcarEnviadoAsync(default, default);
    }
}
