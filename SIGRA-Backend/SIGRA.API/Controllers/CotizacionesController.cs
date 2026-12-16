using Microsoft.AspNetCore.Mvc;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Extensions;
using SIGRA.API.Filters;

namespace SIGRA.API.Controllers;

// Módulo 9 (CRM y prospectos): se exige el permiso del rol (GET lectura, POST escritura, PUT/PATCH edición).
[ApiController]
[PermisoModulo(9)]
[Route("api/cotizaciones")]
public class CotizacionesController(ICotizacionFlujo flujo, CarteraVendedor cartera) : ControllerBase
{
    private ObjectResult Ajeno() => StatusCode(403, new { mensaje = "Ese registro pertenece a la cartera de otro vendedor." });

    [HttpPost]
    public Task<CotizacionDto> Registrar(RegistrarCotizacionDto dto) =>
        flujo.RegistrarAsync(dto, User.ObtenerIdUsuario());

    // El vendedor solo ve las cotizaciones de sus prospectos.
    [HttpGet]
    public async Task<List<CotizacionDto>> Listar()
    {
        var lista = await flujo.ListarAsync();
        if (!CarteraVendedor.EsVendedor(User)) return lista;
        var propios = await cartera.ProspectosAsync(User);
        return lista.Where(c => propios.Contains(c.IdProspecto)).ToList();
    }

    [HttpPut("{idCotizacion:int}")]
    public Task<CotizacionDto> Actualizar(
        int idCotizacion,
        RegistrarCotizacionDto dto) =>
        flujo.ActualizarAsync(idCotizacion, dto, User.ObtenerIdUsuario());

    [HttpGet("{idCotizacion:int}")]
    public async Task<IActionResult> Obtener(int idCotizacion)
    {
        var cotizacion = await flujo.ObtenerAsync(idCotizacion);
        if (cotizacion is null) return NotFound();
        return await cartera.PuedeAsync(User, "Prospecto", cotizacion.IdProspecto) ? Ok(cotizacion) : Ajeno();
    }

    [HttpPatch("{idCotizacion:int}/estado")]
    public Task<CotizacionDto> CambiarEstado(
        int idCotizacion,
        CambiarEstadoCotizacionDto dto) =>
        flujo.CambiarEstadoAsync(idCotizacion, dto, User.ObtenerIdUsuario());

    [HttpPatch("{idCotizacion:int}/desactivar")]
    public Task<CotizacionDto> Desactivar(int idCotizacion) =>
        flujo.DesactivarAsync(idCotizacion, User.ObtenerIdUsuario());
}
