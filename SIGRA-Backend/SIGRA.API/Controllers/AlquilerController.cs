using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Extensions;
using SIGRA.API.Filters;

namespace SIGRA.API.Controllers;

// Módulo 3 (Alquiler de radios y repetidoras): lo que cada rol puede leer, crear o editar sale de "Roles y permisos".
[ApiController]
[PermisoModulo(3)]
[Route("api/alquiler")]
public class AlquilerController : ControllerBase
{
    private const string RolAdministrador = "Administrador del sistema";
    private const string RolVendedor = "Vendedor / Ejecutivo de cuenta";
    private const string RolesContactos = RolAdministrador + "," + RolVendedor;
    private const string RolesAtencionContactos = RolesContactos + ",Recepcionista";
    private const string RolesRadios = RolAdministrador + ",Coordinador tecnico,Tecnico";
    // Margen sobre los 10 MB permitidos para que la validación del sistema (y su mensaje) responda antes que el servidor.
    private const long LimiteSolicitudBytes = 50 * 1024 * 1024;

    private readonly IAlquilerFlujo _flujo;

    public AlquilerController(IAlquilerFlujo flujo) => _flujo = flujo;

    // ---------- Contactos iniciales ----------
    [HttpGet("vendedores")]
    [RolesPermitidos(RolesAtencionContactos)]
    public async Task<ActionResult<List<VendedorDto>>> Vendedores() => Ok(await _flujo.ListarVendedoresAsync());

    [HttpGet("contactos/sugerencia")]
    [RolesPermitidos(RolesAtencionContactos)]
    public async Task<ActionResult<SugerenciaContactoDto>> Sugerencia([FromQuery] string empresa) =>
        Ok(await _flujo.ObtenerSugerenciaContactoAsync(empresa));

    [HttpGet("contactos")]
    [RolesPermitidos(RolesAtencionContactos + ",Gerente")]
    public async Task<ActionResult<List<ContactoDto>>> Contactos()
    {
        // Cada vendedor solo ve los contactos que tiene asignados.
        int? idVendedor = User.TieneRol(RolVendedor) ? User.ObtenerIdUsuario() : null;
        return Ok(await _flujo.ListarContactosAsync(idVendedor));
    }

    [HttpGet("contactos/{idContacto:int}")]
    [RolesPermitidos(RolesAtencionContactos + ",Gerente")]
    public async Task<ActionResult<DetalleContactoDto>> Contacto(int idContacto) =>
        Ok(await _flujo.ObtenerContactoAsync(idContacto));

    [HttpPost("contactos")]
    [RolesPermitidos(RolesAtencionContactos)]
    public async Task<ActionResult<RegistrarContactoResultadoDto>> RegistrarContacto([FromBody] RegistrarContactoDto dto) =>
        Ok(await _flujo.RegistrarContactoAsync(dto, User.ObtenerIdUsuario()));

    [HttpPut("contactos/{idContacto:int}/vendedor")]
    [RolesPermitidos(RolAdministrador)]
    public async Task<ActionResult<DetalleContactoDto>> Reasignar(int idContacto, [FromBody] ReasignarContactoDto dto) =>
        Ok(await _flujo.ReasignarContactoAsync(idContacto, dto, User.ObtenerIdUsuario()));

    // ---------- Contratos ----------
    [HttpGet("clientes")]
    public async Task<ActionResult<List<ClienteDto>>> Clientes() => Ok(await _flujo.ListarClientesAsync());

    [HttpGet("equipos-disponibles")]
    [RolesPermitidos(RolesContactos)]
    public async Task<ActionResult<List<EquipoDisponibleDto>>> EquiposDisponibles() =>
        Ok(await _flujo.ListarEquiposParaContratoAsync());

    private bool EsTecnico => User.TieneRol("Tecnico");

    // El vendedor consulta su cartera y el técnico solo los equipos que tiene asignados.
    [HttpGet("contratos")]
    public async Task<IActionResult> Contratos([FromQuery] FiltroContratosDto filtro)
    {
        filtro.IdTecnico = null;
        if (User.TieneRol(RolVendedor)) filtro.IdVendedor = User.ObtenerIdUsuario();
        if (!EsTecnico) return Ok(await _flujo.ListarContratosAsync(filtro));

        filtro.IdTecnico = User.ObtenerIdUsuario();
        filtro.IdVendedor = null;
        filtro.Moneda = null;
        var contratos = await _flujo.ListarContratosAsync(filtro);
        return Ok(contratos.Select(ContratoOperativoDto.De));
    }

    [HttpGet("contratos/{idContrato:int}")]
    public async Task<IActionResult> Contrato(int idContrato)
    {
        if (EsTecnico)
        {
            var contrato = await ContratoTecnicoAsync(idContrato);
            if (contrato is null) return StatusCode(403, new { mensaje = "No tiene acceso a este contrato." });
            return Ok(new { contrato = ContratoOperativoDto.De(contrato), equipos = contrato.EquiposAsignados });
        }
        if (!await PuedeVerContratoAsync(idContrato))
            return StatusCode(403, new { mensaje = "No tiene acceso a este contrato." });

        return Ok(await _flujo.ObtenerContratoAsync(idContrato));
    }

    private async Task<ContratoDto?> ContratoTecnicoAsync(int idContrato) =>
        (await _flujo.ListarContratosAsync(new FiltroContratosDto { IdTecnico = User.ObtenerIdUsuario() }))
            .SingleOrDefault(c => c.IdContrato == idContrato);

    private async Task<bool> PuedeVerContratoAsync(int idContrato)
    {
        if (User.TieneRol(RolVendedor))
            return (await _flujo.ListarContratosAsync(new FiltroContratosDto { IdVendedor = User.ObtenerIdUsuario() })).Any(c => c.IdContrato == idContrato);
        return true;
    }

    [HttpPost("contratos")]
    [RolesPermitidos(RolesContactos)]
    public async Task<ActionResult<DetalleContratoDto>> RegistrarContrato([FromBody] RegistrarContratoDto dto)
    {
        var idUsuario = User.ObtenerIdUsuario();
        int? idVendedor = User.TieneRol(RolVendedor) ? idUsuario : null;
        return Ok(await _flujo.RegistrarContratoAsync(dto, idVendedor, idUsuario));
    }

    // GCFS-007: edición de un contrato en borrador.
    [HttpPut("contratos/{idContrato:int}")]
    [RolesPermitidos(RolesContactos)]
    public async Task<ActionResult<DetalleContratoDto>> EditarContrato(int idContrato, [FromBody] RegistrarContratoDto dto) =>
        Ok(await _flujo.EditarContratoAsync(idContrato, dto, User.ObtenerIdUsuario(), User.TieneRol(RolAdministrador)));

    // GCFS-008: activación con el documento firmado (PDF).
    [HttpPost("contratos/{idContrato:int}/activar")]
    [RolesPermitidos(RolesContactos)]
    [RequestSizeLimit(LimiteSolicitudBytes)]
    public async Task<ActionResult<DetalleContratoDto>> ActivarContrato(int idContrato, [FromForm] ActivarContratoForm form)
    {
        byte[]? contenido = null;
        if (form.Archivo is { Length: > 0 })
        {
            using var memoria = new MemoryStream();
            await form.Archivo.CopyToAsync(memoria);
            contenido = memoria.ToArray();
        }

        return Ok(await _flujo.ActivarContratoAsync(idContrato, form.FechaFirma, form.FechaInicioReal, form.Archivo?.FileName, contenido,
            User.ObtenerIdUsuario(), User.TieneRol(RolAdministrador)));
    }

    [HttpGet("contratos/{idContrato:int}/documentos/{idDocumento:int}")]
    public async Task<IActionResult> DescargarDocumento(int idContrato, int idDocumento)
    {
        // El documento firmado lleva montos y cláusulas: el técnico no lo descarga, y el vendedor solo los de su cartera.
        if (EsTecnico || !await PuedeVerContratoAsync(idContrato))
            return StatusCode(403, new { mensaje = "No tiene acceso a este documento." });
        var archivo = await _flujo.ObtenerDocumentoContratoAsync(idContrato, idDocumento);
        return File(archivo.Contenido, "application/pdf", archivo.Nombre);
    }

    [HttpPut("contratos/{idContrato:int}/accesorios")]
    [RolesPermitidos(RolesContactos)]
    public async Task<ActionResult<DetalleContratoDto>> GuardarAccesorios(int idContrato, [FromBody] GuardarAccesoriosContratoDto dto) =>
        Ok(await _flujo.GuardarAccesoriosContratoAsync(idContrato, dto, User.ObtenerIdUsuario(), User.TieneRol(RolAdministrador)));

    [HttpPost("contratos/{idContrato:int}/renovar")]
    [RolesPermitidos(RolesContactos)]
    public async Task<ActionResult<DetalleContratoDto>> Renovar(int idContrato, [FromBody] RenovarContratoDto dto) =>
        Ok(await _flujo.RenovarContratoAsync(idContrato, dto, User.ObtenerIdUsuario(), User.TieneRol(RolAdministrador)));

    [HttpPost("contratos/{idContrato:int}/cancelar")]
    [RolesPermitidos(RolesContactos)]
    public async Task<ActionResult<DetalleContratoDto>> Cancelar(int idContrato, [FromBody] CancelarContratoDto dto) =>
        Ok(await _flujo.CancelarContratoAsync(idContrato, dto, User.ObtenerIdUsuario(), User.TieneRol(RolAdministrador)));

    [HttpGet("contratos/{idContrato:int}/renovaciones")]
    [RolesPermitidos(RolesContactos)]
    public async Task<ActionResult<List<RenovacionDto>>> Renovaciones(int idContrato) =>
        Ok(await _flujo.ListarRenovacionesAsync(idContrato, User.ObtenerIdUsuario(), User.TieneRol(RolAdministrador)));

    // Bitácora completa del contrato: solo el Administrador, y solo de lectura.
    [HttpGet("contratos/{idContrato:int}/auditoria")]
    [RolesPermitidos(RolAdministrador)]
    public async Task<ActionResult<List<AuditoriaContratoDto>>> Auditoria(int idContrato) =>
        Ok(await _flujo.ListarAuditoriaContratoAsync(idContrato));

    [HttpPut("contratos/{idContrato:int}/auditoria/{idAuditoria:long}")]
    [HttpDelete("contratos/{idContrato:int}/auditoria/{idAuditoria:long}")]
    [RolesPermitidos(RolAdministrador)]
    public ActionResult AuditoriaSoloLectura(int idContrato, long idAuditoria) =>
        throw new ReglaNegocioException("La bitácora de auditoría es de solo lectura: sus eventos no se pueden editar ni eliminar.");

    // ---------- Radios en alquiler ----------
    [HttpGet("radios")]
    public async Task<ActionResult<List<RadioDto>>> Radios([FromQuery] string? texto) =>
        Ok(await _flujo.ListarRadiosAsync(texto));

    [HttpGet("radios/serie/{numeroSerie}")]
    public async Task<ActionResult<RadioDto>> RadioPorSerie(string numeroSerie) =>
        Ok(await _flujo.ObtenerRadioPorSerieAsync(numeroSerie));

    [HttpGet("radios/{idRadio:int}/baterias")]
    public async Task<ActionResult<List<CambioBateriaDto>>> Baterias(int idRadio) =>
        Ok(await _flujo.ListarBateriasAsync(idRadio));

    [HttpGet("baterias/alertas")]
    public async Task<ActionResult<List<RadioDto>>> BateriasPorCambiar() =>
        Ok(await _flujo.ListarRadiosConBateriaPorCambiarAsync());

    [HttpPost("radios/bateria")]
    [RolesPermitidos(RolesRadios)]
    public async Task<ActionResult<RadioDto>> CambiarBateria([FromBody] RegistrarBateriaDto dto) =>
        Ok(await _flujo.RegistrarCambioBateriaAsync(dto, User.ObtenerIdUsuario()));

    [HttpPost("radios")]
    [RolesPermitidos(RolesRadios)]
    public async Task<ActionResult<DetalleContratoDto>> AgregarRadio([FromBody] AgregarRadioDto dto)
    {
        if (!EsTecnico) return Ok(await _flujo.AgregarRadioAContratoAsync(dto, User.ObtenerIdUsuario()));
        if (dto.IdContrato is not int id || await ContratoTecnicoAsync(id) is null)
            return StatusCode(403, new { mensaje = "No tiene acceso a este contrato." });
        await _flujo.AgregarRadioAContratoAsync(dto, User.ObtenerIdUsuario());
        return NoContent();
    }

    // ---------- Fichas técnicas de repetidoras (CARR-009) ----------
    [HttpGet("repetidoras")]
    public async Task<ActionResult<List<RepetidoraDto>>> Repetidoras([FromQuery] string? texto, [FromQuery] bool? facturable) =>
        Ok(await _flujo.ListarRepetidorasAsync(texto, facturable));

    [HttpGet("repetidoras/serie/{numeroSerie}")]
    public async Task<ActionResult<RepetidoraDto>> RepetidoraPorSerie(string numeroSerie) =>
        Ok(await _flujo.ObtenerRepetidoraPorSerieAsync(numeroSerie));

    [HttpPost("repetidoras/ficha")]
    [RolesPermitidos(RolesRadios)]
    public async Task<ActionResult<RepetidoraDto>> RegistrarFichaRepetidora([FromBody] GuardarFichaRepetidoraDto dto) =>
        Ok(await _flujo.GuardarFichaRepetidoraAsync(dto, false, User.ObtenerIdUsuario()));

    [HttpPut("repetidoras/ficha")]
    [RolesPermitidos(RolesRadios)]
    public async Task<ActionResult<RepetidoraDto>> ActualizarFichaRepetidora([FromBody] GuardarFichaRepetidoraDto dto) =>
        Ok(await _flujo.GuardarFichaRepetidoraAsync(dto, true, User.ObtenerIdUsuario()));

    // ---------- Checklist previo a la instalación (CARR-011) ----------
    [HttpGet("repetidoras/{numeroSerie}/checklist")]
    public async Task<ActionResult<ChecklistRepetidoraDto>> Checklist(string numeroSerie) =>
        Ok(await _flujo.ObtenerChecklistAsync(numeroSerie));

    [HttpPost("repetidoras/{numeroSerie}/checklist")]
    [RolesPermitidos(RolesRadios)]
    public async Task<ActionResult<ChecklistRepetidoraDto>> GuardarChecklist(string numeroSerie, [FromBody] GuardarChecklistDto dto) =>
        Ok(await _flujo.GuardarChecklistAsync(numeroSerie, dto, User.ObtenerIdUsuario()));

    // ---------- Documentos técnicos de la repetidora (CARR-012) ----------
    [HttpGet("repetidoras/{numeroSerie}/documentos")]
    public async Task<ActionResult<List<DocumentoRepetidoraDto>>> Documentos(string numeroSerie) =>
        Ok(await _flujo.ListarDocumentosAsync(numeroSerie));

    [HttpPost("repetidoras/{numeroSerie}/documentos")]
    [RolesPermitidos(RolesRadios)]
    [RequestSizeLimit(LimiteSolicitudBytes)]
    public async Task<ActionResult<DocumentoRepetidoraDto>> AdjuntarDocumento(string numeroSerie, [FromForm] SubirDocumentoFormulario formulario)
    {
        byte[]? contenido = null;
        if (formulario.Archivo is not null)
        {
            using var memoria = new MemoryStream();
            await formulario.Archivo.CopyToAsync(memoria);
            contenido = memoria.ToArray();
        }

        var dto = new SubirDocumentoDto
        {
            NombreArchivo = formulario.Archivo?.FileName,
            Contenido = contenido,
            TipoDocumento = formulario.TipoDocumento,
            NombreDocumento = formulario.NombreDocumento
        };
        return Ok(await _flujo.AdjuntarDocumentoAsync(numeroSerie, dto, User.ObtenerIdUsuario()));
    }

    [HttpGet("repetidoras/documentos/{idDocumento:int}/archivo")]
    public async Task<IActionResult> DescargarDocumento(int idDocumento, [FromQuery] bool descargar = true)
    {
        var documento = await _flujo.ObtenerDocumentoAsync(idDocumento);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return descargar
            ? File(documento.Contenido, documento.TipoContenido, documento.NombreArchivo)
            : File(documento.Contenido, documento.TipoContenido);
    }

    // ---------- Bitácora de mantenimiento de la repetidora (CARR-013) ----------
    [HttpGet("repetidoras/{numeroSerie}/bitacora")]
    public async Task<ActionResult<List<BitacoraMantenimientoDto>>> BitacoraRepetidora(string numeroSerie) =>
        Ok(await _flujo.ObtenerBitacoraRepetidoraAsync(numeroSerie));
}

// Formulario multipart de la carga de documentos (clase propia para que Swagger pueda describir el archivo).
public class SubirDocumentoFormulario
{
    public IFormFile? Archivo { get; set; }
    public string? TipoDocumento { get; set; }
    public string? NombreDocumento { get; set; }
}

public class ActivarContratoForm
{
    public IFormFile? Archivo { get; set; }
    public DateTime? FechaFirma { get; set; }
    public DateTime? FechaInicioReal { get; set; }
}
