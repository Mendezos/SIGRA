using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Servicios;
using SIGRA.API.Filters;

namespace SIGRA.API.Controllers;

[ApiController]
[Route("api/giras-auditoria")]
[PermisoModulo(8)]
[RolesPermitidos("Administrador del sistema", Order = -1, MensajeDenegado = "Esta sección es exclusiva para el rol Administrador")]
public class GirasAuditoriaController(IGirasFlujo flujo, IExportacionService exportacion) : ControllerBase
{
    [HttpGet]
    public Task<List<AuditoriaGiraDto>> Consultar([FromQuery] FiltroAuditoriaGirasDto filtro) => flujo.AuditoriaAsync(filtro);

    [HttpGet("exportar")]
    public async Task<IActionResult> Exportar([FromQuery] FiltroAuditoriaGirasDto filtro, [FromQuery] string formato = "pdf")
    {
        var eventos = await flujo.AuditoriaAsync(filtro);
        var filas = eventos.Select(e => (IReadOnlyList<string>)new[] {
            e.IdGira?.ToString() ?? "", e.Usuario, e.Accion, e.Fecha.ToString("dd/MM/yyyy HH:mm:ss"), e.Detalle ?? ""
        }).ToList();
        var periodo = $"Desde {filtro.Desde?.ToString("dd/MM/yyyy") ?? "inicio"} hasta {filtro.Hasta?.ToString("dd/MM/yyyy") ?? "hoy"}";
        var archivo = exportacion.Tabla("Auditoría de giras - " + periodo,
            new[] { "Gira", "Usuario", "Acción", "Fecha y hora CR", "Detalle" }, filas, formato, "auditoria-giras");
        return File(archivo.Contenido, archivo.TipoContenido, archivo.Nombre);
    }
}
