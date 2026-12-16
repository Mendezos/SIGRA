using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Flujo;

/// <summary>Cambio de contraseña de otra persona, hecho por el administrador o por la gerencia.</summary>
public interface IPasswordCuentasFlujo
{
    Task<PaginaDto<CuentaDirectorioDto>> ListarDirectorioAsync(FiltroCuentasDto filtro);

    /// <returns>Verdadero si se pudo avisar por correo a la persona.</returns>
    Task<bool> CambiarPasswordAsync(int idUsuario, CambiarPasswordCuentaDto dto, int idAutor);
}
