using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Interfaces.InterfacesDA;

public interface IInicioDA
{
    Task<IndicadoresSistemaDto> ObtenerIndicadoresAsync(int? idTecnico = null);
}

public interface IInformesDA
{
    Task<TablaInformeDto> ConsultarAsync(string clave, DateOnly? desde, DateOnly? hasta, string? numeroSerie, int idUsuario, string? cliente = null);
    Task<bool> ExisteEquipoAsync(string numeroSerie);
    Task GuardarAsync(int idUsuario, string clave, string titulo, string periodo, string formato, ArchivoExportadoDto archivo);
    Task<List<InformeGeneradoDto>> ListarAsync(int idUsuario);
    Task<ArchivoExportadoDto?> ObtenerArchivoAsync(int idInforme, int idUsuario);
}
