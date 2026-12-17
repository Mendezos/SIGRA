using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Extensions;
using SIGRA.API.Filters;

namespace SIGRA.API.Controllers;

[ApiController]
[Route("api/cuentas")]
[Authorize(Roles = "Administrador del sistema")]
[PermisoModulo(1)]
public class CuentasController : ControllerBase
{
    private readonly ICuentaFlujo _flujo;
    private readonly IGestionCuentasFlujo _gestion;

    public CuentasController(ICuentaFlujo flujo, IGestionCuentasFlujo gestion)
    {
        _flujo = flujo;
        _gestion = gestion;
    }

    [HttpGet("{idUsuario:int}/estado")]
    public async Task<ActionResult<EstadoCuentaDto>> Estado(int idUsuario)
    {
        return Ok(await _flujo.ObtenerEstadoAsync(idUsuario));
    }

    [HttpGet("bloqueadas")]
    public async Task<ActionResult<List<EstadoCuentaDto>>> Bloqueadas()
    {
        return Ok(await _flujo.ObtenerCuentasBloqueadasAsync());
    }

    [HttpPost("{idUsuario:int}/desbloquear")]
    public async Task<IActionResult> Desbloquear(int idUsuario, [FromBody] DesbloquearCuentaDto dto)
    {
        var notificado = await _flujo.DesbloquearCuentaAsync(idUsuario, User.ObtenerIdUsuario(), dto.Motivo);

        return Ok(new RespuestaMensajeDto
        {
            Mensaje = notificado
                ? "Cuenta desbloqueada correctamente. Se notificó al usuario por correo."
                : "Cuenta desbloqueada correctamente. No se pudo enviar el correo de aviso al usuario."
        });
    }

    [HttpGet]
    [PermisoCuentas("Lectura")]
    public async Task<IActionResult> Listar([FromQuery] FiltroCuentasDto filtro) =>
        Ok(await _gestion.ListarAsync(filtro));

    // Evitar el correo en la URL y en los registros de acceso.
    [HttpGet("detalle")]
    [PermisoCuentas("Lectura")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Detalle([FromHeader(Name = "X-Cuenta-Correo")] string correo)
    {
        if (string.IsNullOrWhiteSpace(correo) || correo.Length > 1350) return BadRequest();
        var cuenta = await _gestion.ObtenerPorCorreoAsync(Uri.UnescapeDataString(correo));
        return cuenta is null ? NotFound(new { mensaje = "La cuenta no existe." }) : Ok(cuenta);
    }

    // Detalle con datos personales: una cuenta a la vez y solo con permiso de lectura.
    [HttpGet("{idUsuario:int}")]
    [PermisoCuentas("Lectura")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Obtener(int idUsuario)
    {
        var cuenta = await _gestion.ObtenerAsync(idUsuario);
        return cuenta is null ? NotFound(new { mensaje = "La cuenta no existe." }) : Ok(cuenta);
    }

    [HttpPost]
    [PermisoCuentas("Escritura")]
    public async Task<IActionResult> Crear([FromBody] CrearCuentaDto dto)
    {
        var idUsuario = await _gestion.CrearAsync(dto, User.ObtenerIdUsuario());
        return CreatedAtAction(nameof(Estado), new { idUsuario }, new { idUsuario });
    }

    [HttpPut("{idUsuario:int}")]
    [PermisoCuentas("Edicion")]
    public async Task<IActionResult> Editar(
        int idUsuario, [FromBody] DatosCuentaDto dto)
    {
        await _gestion.EditarAsync(idUsuario, dto, User.ObtenerIdUsuario());
        return Ok(new RespuestaMensajeDto
        {
            Mensaje = "Cuenta actualizada correctamente."
        });
    }

    [HttpPatch("{idUsuario:int}/estado")]
    [PermisoCuentas("Eliminacion")]
    public async Task<IActionResult> CambiarEstado(
        int idUsuario, [FromBody] CambiarEstadoCuentaDto dto)
    {
        await _gestion.CambiarEstadoAsync(idUsuario, dto, User.ObtenerIdUsuario());
        return Ok(new RespuestaMensajeDto
        {
            Mensaje = "Estado actualizado correctamente."
        });
    }

    [HttpPatch("{idUsuario:int}/rol")]
    [PermisoCuentas("Edicion")]
    public async Task<IActionResult> CambiarRol(
        int idUsuario, [FromBody] CambiarRolCuentaDto dto)
    {
        await _gestion.CambiarRolAsync(idUsuario, dto, User.ObtenerIdUsuario());
        return Ok(new RespuestaMensajeDto
        {
            Mensaje = "Rol actualizado correctamente."
        });
    }

    [HttpGet("resumen")]
    [PermisoCuentas("Lectura")]
    public async Task<IActionResult> Resumen() =>
        Ok(await _gestion.ResumenAsync());

    [HttpGet("opciones")]
    [PermisoCuentas("Lectura")]
    public async Task<IActionResult> Opciones() =>
        Ok(await _gestion.OpcionesAsync());

    [HttpGet("roles")]
    [PermisoCuentas("Lectura")]
    public async Task<IActionResult> Roles() =>
        Ok(await _gestion.RolesAsync());

    [HttpGet("auditoria")]
    [PermisoCuentas("Lectura")]
    public async Task<IActionResult> Auditoria(
        [FromQuery] FiltroAuditoriaDto filtro) =>
        Ok(await _gestion.AuditoriaAsync(filtro));
    }
