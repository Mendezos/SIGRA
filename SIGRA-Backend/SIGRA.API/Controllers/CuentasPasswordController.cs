using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Extensions;

namespace SIGRA.API.Controllers;

/// <summary>
/// Cambio de contraseña de otras personas. A diferencia de <see cref="CuentasController"/> (solo administrador),
/// este también lo puede usar la gerencia, que solo ve un directorio sin datos personales.
/// </summary>
[ApiController]
[Route("api/cuentas")]
[Authorize(Roles = "Administrador del sistema,Gerente")]
public class CuentasPasswordController : ControllerBase
{
    private readonly IPasswordCuentasFlujo _flujo;

    public CuentasPasswordController(IPasswordCuentasFlujo flujo) => _flujo = flujo;

    [HttpGet("directorio")]
    public async Task<IActionResult> Directorio([FromQuery] FiltroCuentasDto filtro) =>
        Ok(await _flujo.ListarDirectorioAsync(filtro));

    [HttpPost("{idUsuario:int}/password")]
    public async Task<IActionResult> CambiarPassword(int idUsuario, [FromBody] CambiarPasswordCuentaDto dto)
    {
        var avisado = await _flujo.CambiarPasswordAsync(idUsuario, dto, User.ObtenerIdUsuario());

        return Ok(new RespuestaMensajeDto
        {
            Mensaje = avisado
                ? "Contraseña cambiada. Se cerraron las sesiones de la persona y se le avisó por correo."
                : "Contraseña cambiada. Se cerraron las sesiones de la persona. No se pudo enviarle el aviso por correo."
        });
    }
}
