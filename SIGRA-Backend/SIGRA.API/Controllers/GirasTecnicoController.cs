using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.API.Extensions;
using SIGRA.API.Filters;

namespace SIGRA.API.Controllers;

[ApiController]
[Route("api/giras/{id:int}/operaciones-tecnico")]
[RolesPermitidos("Tecnico", Estricto = true)]
public class GirasTecnicoController(IGirasFlujo flujo, IUsuarioDA usuarios, IRolPermisoDA permisos) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Operar(int id, OperacionTecnicoGiraDto dto)
    {
        var idUsuario = User.ObtenerIdUsuario();
        var usuario = await usuarios.ObtenerPorIdAsync(idUsuario);
        if (usuario is null || !usuario.Activo) return Forbid();
        var permiso = (await permisos.ObtenerPorRolAsync(usuario.IdRol)).FirstOrDefault(p => p.IdModulo == 8);
        if (permiso?.Lectura != true) return Forbid();
        await flujo.OperacionTecnicoAsync(id, idUsuario, dto);
        return NoContent();
    }
}
