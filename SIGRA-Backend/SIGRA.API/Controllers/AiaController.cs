using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Extensions;
using SIGRA.API.Filters;

namespace SIGRA.API.Controllers;

// Módulo 6 (Asistente de IA), AIA-005 a 010. La configuración, la revisión y el historial son del administrador (el permiso del
// módulo 6 se exige aquí y el flujo comprueba además el rol). Los avisos los ve y resuelve cada responsable según su permiso
// sobre el módulo de origen (boletas o clientes), por eso esos endpoints validan en el flujo.
[ApiController]
[Route("api/aia")]
public class AiaController(IAiaFlujo flujo, IAiaAsistenteFlujo asistente, IAiaConsultasFlujo consultas, IAiaAyudasFlujo ayudas) : ControllerBase
{
    // ----- Reglas configurables (AIA-008) -----

    [HttpGet("reglas"), PermisoModulo(6)]
    public async Task<ActionResult<List<AiaReglaDto>>> Reglas() => Ok(await flujo.ListarReglasAsync(User.ObtenerIdUsuario()));

    [HttpGet("usuarios"), PermisoModulo(6)]
    public async Task<ActionResult<List<AiaUsuarioOpcionDto>>> Usuarios() =>
        Ok(await flujo.ListarUsuariosResponsablesAsync(User.ObtenerIdUsuario()));

    [HttpGet("reglas/{codigo}/historial"), PermisoModulo(6)]
    public async Task<ActionResult<List<AiaReglaVersionDto>>> HistorialRegla(string codigo) =>
        Ok(await flujo.HistorialReglaAsync(codigo, User.ObtenerIdUsuario()));

    [HttpPut("reglas/{codigo}"), PermisoModulo(6)]
    public async Task<ActionResult<AiaReglaDto>> GuardarRegla(string codigo, [FromBody] GuardarAiaReglaDto dto) =>
        Ok(await flujo.GuardarReglaAsync(codigo, dto, User.ObtenerIdUsuario()));

    [HttpPost("reglas/{codigo}/probar"), PermisoModulo(6)]
    public async Task<ActionResult<ResultadoPruebaReglaDto>> ProbarRegla(string codigo, [FromBody] ProbarAiaReglaDto dto) =>
        Ok(await flujo.ProbarReglaAsync(codigo, dto, User.ObtenerIdUsuario()));

    // ----- Asistente (AIA-001 y 011) -----

    // Hace una llamada mínima a Claude para comprobar llave, saldo y modelo. Un fallo se informa en el resultado, no como error de la API.
    [HttpPost("modelo/probar"), PermisoModulo(6)]
    public async Task<ActionResult<ResultadoPruebaModeloDto>> ProbarModelo() => Ok(await asistente.ProbarModeloAsync(User.ObtenerIdUsuario()));

    // Chatbot. Lo usa cualquier empleado con sesión (el flujo rechaza cuentas de cliente); lo que puede ver lo decide el permiso de su rol.
    [HttpPost("chat")]
    public async Task<ActionResult<RespuestaChatAiaDto>> Chat([FromBody] SolicitudChatAiaDto solicitud) =>
        Ok(await asistente.ConversarAsync(solicitud, User.ObtenerIdUsuario()));

    // ----- Ayudas en boletas (AIA-002, 003 y 004) -----
    // No llevan permiso del módulo 6: las usa quien trabaja la boleta. El flujo valida el permiso sobre boletas y que un técnico solo vea las suyas.

    [HttpGet("boletas/{idTicket:int}/ayudas")]
    public async Task<ActionResult<ResultadoAyudasBoletaDto>> AyudasBoleta(int idTicket) => Ok(await ayudas.ListarAsync(idTicket, User.ObtenerIdUsuario()));

    [HttpPost("boletas/{idTicket:int}/ayudas")]
    public async Task<ActionResult<ResultadoAyudasBoletaDto>> GenerarAyudasBoleta(int idTicket) => Ok(await ayudas.GenerarAsync(idTicket, User.ObtenerIdUsuario()));

    [HttpPost("ayudas/{idSugerencia:long}/decidir")]
    public async Task<ActionResult<AiaSugerenciaDto>> DecidirAyuda(long idSugerencia, [FromBody] DecidirAiaSugerenciaDto dto) =>
        Ok(await ayudas.DecidirAsync(idSugerencia, dto, User.ObtenerIdUsuario()));

    // Diagnóstico del administrador: ejecuta una consulta del catálogo con sus permisos, igual que lo hará el chatbot. Cuerpo: los argumentos ({} si no tiene).
    [HttpPost("consultas/{codigo}"), PermisoModulo(6)]
    public async Task<ActionResult<ResultadoConsultaAiaDto>> Consulta(string codigo, [FromBody] JsonElement argumentos) =>
        Ok(await consultas.EjecutarAsync(codigo, argumentos.GetRawText(), User.ObtenerIdUsuario(), "Usuario"));

    // ----- Historial del agente (AIA-010) -----

    [HttpGet("historial"), PermisoModulo(6)]
    public async Task<ActionResult<PaginaAiaHistorialDto>> Historial([FromQuery] FiltroAiaHistorialDto filtro) =>
        Ok(await flujo.ConsultarHistorialAsync(filtro, User.ObtenerIdUsuario()));

    [HttpGet("historial/{idAccion:long}"), PermisoModulo(6)]
    public async Task<ActionResult<DetalleEventoAiaDto>> DetalleEvento(long idAccion) =>
        Ok(await flujo.ObtenerEventoAsync(idAccion, User.ObtenerIdUsuario()));

    // ----- Revisión del administrador (AIA-009) -----

    [HttpGet("revision"), PermisoModulo(6)]
    public async Task<ActionResult<PaginaAiaSugerenciasDto>> ParaRevisar([FromQuery] FiltroAiaSugerenciasDto filtro) =>
        Ok(await flujo.ListarParaRevisarAsync(filtro, User.ObtenerIdUsuario()));

    [HttpPost("sugerencias/{idSugerencia:long}/revisar"), PermisoModulo(6)]
    public async Task<ActionResult<AiaSugerenciaDto>> Revisar(long idSugerencia, [FromBody] RevisarAiaSugerenciaDto dto) =>
        Ok(await flujo.RevisarAsync(idSugerencia, dto, User.ObtenerIdUsuario()));

    // ----- Avisos para los responsables (AIA-005 y AIA-007) -----

    [HttpGet("avisos")]
    public async Task<ActionResult<PaginaAiaSugerenciasDto>> Avisos([FromQuery] FiltroAiaSugerenciasDto filtro) =>
        Ok(await flujo.ListarAvisosAsync(filtro, User.ObtenerIdUsuario()));

    [HttpPost("avisos/{idSugerencia:long}/decidir")]
    public async Task<ActionResult<AiaSugerenciaDto>> Decidir(long idSugerencia, [FromBody] DecidirAiaSugerenciaDto dto) =>
        Ok(await flujo.DecidirAsync(idSugerencia, dto, User.ObtenerIdUsuario()));

    // Ejecuta las detecciones sin esperar a la tarea automática (por ejemplo, tras cambiar una regla).
    [HttpPost("detecciones/ejecutar"), PermisoModulo(6)]
    public async Task<ActionResult<ResultadoDeteccionAiaDto>> EjecutarDetecciones() =>
        Ok(await flujo.EjecutarDeteccionesManualAsync(User.ObtenerIdUsuario()));
}
