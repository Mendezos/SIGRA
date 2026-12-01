using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Extensions;

namespace SIGRA.API.Controllers;

// Inicio e informes: disponibles para cualquier sesión; el flujo filtra por los permisos de cada módulo.
[ApiController]
[Route("api")]
public class InicioController(IInicioFlujo inicio, IInformesFlujo informes) : ControllerBase
{
    private int Usuario => User.ObtenerIdUsuario();

    [HttpGet("inicio")]
    public Task<InicioDto> Obtener() => inicio.ObtenerAsync(Usuario);

    [HttpGet("informes/tipos")]
    public Task<List<TipoInformeDto>> Tipos() => informes.TiposAsync(Usuario);

    [HttpGet("informes")]
    public Task<List<InformeGeneradoDto>> Listar() => informes.ListarAsync(Usuario);

    // El mismo informe para consultarlo en pantalla antes de exportarlo.
    [HttpPost("informes/vista")]
    public Task<TablaInformeDto> Ver([FromBody] SolicitudInformeDto solicitud) => informes.VerAsync(solicitud, Usuario);

    [HttpPost("informes")]
    public async Task<IActionResult> Generar([FromBody] SolicitudInformeDto solicitud)
    {
        var archivo = await informes.GenerarAsync(solicitud, Usuario);
        return File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre);
    }

    [HttpGet("informes/{id:int}/archivo")]
    public async Task<IActionResult> Descargar(int id)
    {
        var archivo = await informes.DescargarAsync(id, Usuario);
        return File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre);
    }
}
