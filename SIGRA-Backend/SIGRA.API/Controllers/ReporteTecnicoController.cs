using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Extensions;

namespace SIGRA.API.Controllers;

// DAR-029. Los permisos se revisan en el flujo: programar su propio envío no exige escritura sobre el dashboard.
[ApiController]
[Route("api/reporte-tecnico")]
public class ReporteTecnicoController(IReporteTecnicoFlujo flujo) : ControllerBase
{
    private int Usuario => User.ObtenerIdUsuario();

    [HttpGet]
    public async Task<IActionResult> Exportar([FromQuery] int? idTecnico, [FromQuery] string? tipoServicio, [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta, [FromQuery] string formato = "pdf")
    {
        var archivo = await flujo.ExportarAsync(idTecnico, tipoServicio, desde, hasta, formato, Usuario);
        return File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre);
    }

    [HttpGet("programacion")]
    public async Task<IActionResult> Programacion() => Ok(new { programacion = await flujo.ObtenerProgramacionAsync(Usuario) });

    [HttpPut("programacion")]
    public Task<ProgramacionReporteDto> Programar([FromBody] ProgramacionReporteDto dto) => flujo.ProgramarAsync(dto, Usuario);

    [HttpDelete("programacion")]
    public async Task<IActionResult> Cancelar() { await flujo.CancelarProgramacionAsync(Usuario); return NoContent(); }

    [HttpPost("programacion/enviar")]
    public Task<ResultadoEnvioDto> EnviarAhora() => flujo.EnviarAhoraAsync(Usuario);
}
