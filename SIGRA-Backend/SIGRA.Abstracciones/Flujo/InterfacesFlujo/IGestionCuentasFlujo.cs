using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Flujo;

public interface IGestionCuentasFlujo
{
    Task<PaginaDto<CuentaListadoDto>> ListarAsync(FiltroCuentasDto filtro);
    Task<CuentaDto?> ObtenerAsync(int idUsuario);
    Task<CuentaDto?> ObtenerPorCorreoAsync(string correo);

    Task<int> CrearAsync(CrearCuentaDto cuenta, int idAutor);

    Task CambiarEstadoAsync(
        int idUsuario,
        CambiarEstadoCuentaDto dto,
        int idAutor);

    Task EditarAsync(
        int idUsuario,
        DatosCuentaDto dto,
        int idAutor);

    Task CambiarRolAsync(
        int idUsuario,
        CambiarRolCuentaDto dto,
        int idAutor);

    Task<List<RolCuentaDto>> RolesAsync();

    Task<PaginaDto<RegistroAuditoriaDto>> AuditoriaAsync(
        FiltroAuditoriaDto filtro);

    Task<ResumenCuentasDto> ResumenAsync();

    Task<List<OpcionCuentaDto>> OpcionesAsync();
}
