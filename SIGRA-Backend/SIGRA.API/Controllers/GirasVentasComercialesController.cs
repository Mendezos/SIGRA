using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Filters;

namespace SIGRA.API.Controllers;

[ApiController]
[PermisoModulo(7)]
[Route("api/giras-ventas")]
public class GirasVentasComercialesController(IGirasFlujo flujo) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar() => Ok(await flujo.VentasAsync(null));
}
