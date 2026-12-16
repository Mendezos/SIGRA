using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Extensions;
using SIGRA.API.Filters;
using SIGRA.Flujo.Flujos;

namespace SIGRA.API.Controllers;

[ApiController]
[Route("api/giras")]
[PermisoModulo(8)]
public class GirasController(IGirasFlujo flujo, ResumenGiraFlujo resumen, ILogger<GirasController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] bool historial = false) => Ok(await flujo.ListarAsync(
        User.ObtenerIdUsuario(), User.TieneRol("Técnico"), historial));

    [HttpGet("boletas-pendientes")]
    public async Task<IActionResult> BoletasPendientes() => Ok(await flujo.BoletasPendientesAsync(
        User.ObtenerIdUsuario(), User.TieneRol("Técnico")));

    [HttpGet("tecnicos")]
    public async Task<IActionResult> Tecnicos() => Ok(await flujo.TecnicosAsync());

    [HttpGet("vehiculos")]
    public async Task<IActionResult> Vehiculos() => Ok(await flujo.VehiculosAsync());

    [HttpPost("vehiculos")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> CrearVehiculo(CrearVehiculoGiraDto vehiculo)
    {
        await flujo.CrearVehiculoAsync(vehiculo, User.ObtenerIdUsuario());
        return NoContent();
    }

    [HttpGet("clientes")]
    [RolesPermitidos("Administrador del sistema,Coordinador tecnico")]
    public async Task<IActionResult> Clientes() => Ok(await flujo.ClientesAsync());

    [HttpGet("equipos")]
    [RolesPermitidos("Administrador del sistema,Coordinador tecnico,Tecnico")]
    public async Task<IActionResult> Equipos() => Ok(await flujo.EquiposAsync());

    [HttpGet("configuracion")]
    public async Task<IActionResult> Configuracion() => Ok(await flujo.ConfiguracionAsync());

    [HttpPut("configuracion")]
    [RolesPermitidos("Administrador del sistema,Coordinador tecnico")]
    public async Task<IActionResult> GuardarConfiguracion(ConfiguracionGirasDto dto)
    {
        await flujo.GuardarConfiguracionAsync(dto.MinutosJornada, User.ObtenerIdUsuario());
        return NoContent();
    }

    [HttpGet("{id:int}/tecnicos")]
    [RolesPermitidos("Administrador del sistema,Coordinador tecnico")]
    public async Task<IActionResult> TecnicosGira(int id) => Ok(await flujo.TecnicosGiraAsync(id));

    [HttpGet("{id:int}/paradas")]
    public async Task<IActionResult> Paradas(int id) => Ok(await flujo.ParadasAsync(
        id, User.ObtenerIdUsuario(), User.TieneRol("Técnico")));

    [HttpGet("{id:int}/checklist")]
    public async Task<IActionResult> Checklist(int id) => Ok(await flujo.ChecklistAsync(
        id, User.ObtenerIdUsuario(), User.TieneRol("Técnico")));

    [HttpGet("{id:int}/ventas")]
    [RolesPermitidos("Administrador del sistema,Coordinador tecnico")]
    public async Task<IActionResult> Ventas(int id) => Ok(await flujo.VentasAsync(id));

    [HttpPost("{id:int}/clientes")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> AgregarCliente(int id, AgregarClienteGiraDto dto)
    {
        await flujo.AgregarClienteAsync(id, dto, User.ObtenerIdUsuario());
        return NoContent();
    }

    [HttpPut("{id:int}/paradas/orden")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> OrdenarParadas(int id, OrdenParadasGiraDto dto)
    {
        await flujo.OrdenarParadasAsync(id, dto.Paradas, User.ObtenerIdUsuario());
        return NoContent();
    }

    [HttpDelete("{id:int}/clientes/{idGiraCliente:int}")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> QuitarCliente(int id, int idGiraCliente)
    {
        await flujo.QuitarClienteAsync(id, idGiraCliente, User.ObtenerIdUsuario());
        return NoContent();
    }

    [HttpPut("{id:int}/paradas/{idGiraCliente:int}/equipos")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> ActualizarEquipos(int id, int idGiraCliente, ActualizarEquiposGiraDto dto)
    {
        await flujo.ActualizarEquiposAsync(id, idGiraCliente, User.ObtenerIdUsuario(), dto);
        return NoContent();
    }

    [HttpPut("{id:int}/paradas/{idGiraCliente:int}/coordenadas")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> GuardarCoordenadas(int id, int idGiraCliente, CoordenadasGiraDto dto)
    {
        await flujo.GuardarCoordenadasAsync(id, idGiraCliente, User.ObtenerIdUsuario(), dto);
        return NoContent();
    }

    [HttpPost("{id:int}/cerrar")]
    [RolesPermitidos("Coordinador tecnico", Order = -1, MensajeDenegado = "Solo el Coordinador Técnico puede validar el cierre formal de la gira")]
    public async Task<IActionResult> Cerrar(int id, CerrarGiraDto dto)
    {
        using var limiteResumen = new CancellationTokenSource(TimeSpan.FromSeconds(26));
        await flujo.CerrarAsync(id, User.ObtenerIdUsuario(), dto);
        try
        {
            await resumen.GenerarAlCierreAsync(id, limiteResumen.Token);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "La gira {IdGira} se cerró, pero no se pudo guardar su resumen ejecutivo.", id);
        }
        return NoContent();
    }

    [HttpGet("{id:int}/resumen-ejecutivo")]
    [RolesPermitidos("Coordinador tecnico,Administrador del sistema,Gerente")]
    public async Task<IActionResult> ResumenEjecutivo(int id, CancellationToken cancelacion)
    {
        var resultado = await resumen.ConsultarAsync(id, cancelacion);
        return resultado is null ? NotFound() : Ok(resultado);
    }

    [HttpPost]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> Crear(CrearGiraDto dto)
    {
        var id = await flujo.CrearAsync(dto, User.ObtenerIdUsuario());
        return Ok(new { idGira = id, codigo = await flujo.CodigoAsync(id), estado = "Planificada" });
    }

    [HttpGet("sitios-instalacion/historial")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> HistorialInstalaciones([FromQuery] decimal? latitud, [FromQuery] decimal? longitud)
        => Ok(await flujo.HistorialInstalacionesAsync(latitud, longitud));

    [HttpPost("express")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> CrearExpress(CrearGiraExpressDto dto)
    {
        var id = await flujo.CrearExpressAsync(dto, User.ObtenerIdUsuario());
        return Ok(new { idGira = id, codigo = await flujo.CodigoAsync(id), estado = "Planificada" });
    }

    [HttpPut("{id:int}/formalizar")]
    [RolesPermitidos("Coordinador tecnico")]
    public async Task<IActionResult> Formalizar(int id, FormalizarGiraExpressDto dto)
    {
        await flujo.FormalizarExpressAsync(id, dto, User.ObtenerIdUsuario());
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [RolesPermitidos("Administrador del sistema,Coordinador tecnico")]
    public async Task<IActionResult> Cancelar(int id, CancelarGiraDto dto)
    {
        await flujo.CancelarAsync(id, User.ObtenerIdUsuario(), dto.Motivo);
        return NoContent();
    }
}
