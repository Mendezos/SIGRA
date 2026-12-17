using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Interfaces.InterfacesDA;

public interface IGestionCuentasDA
{
    Task<PaginaDto<CuentaListadoDto>> ListarAsync(FiltroCuentasDto filtro);
    Task<CuentaDto?> ObtenerAsync(int idUsuario);
    Task<CuentaDto?> ObtenerPorCorreoAsync(string correo);
    Task<int> GuardarAsync(CambioCuenta cambio);
    Task<List<RolCuentaDto>> RolesAsync();
    Task<PaginaDto<RegistroAuditoriaDto>> AuditoriaAsync(FiltroAuditoriaDto filtro);
    Task<ResumenCuentasDto> ResumenAsync();
    Task<List<OpcionCuentaDto>> OpcionesAsync();
}
