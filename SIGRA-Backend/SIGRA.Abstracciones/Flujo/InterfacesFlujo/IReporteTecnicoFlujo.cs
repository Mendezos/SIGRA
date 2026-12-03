using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Flujo;

public interface IReporteTecnicoFlujo
{
    Task<ArchivoExportadoDto> ExportarAsync(int? idTecnico, string? tipoServicio, DateTime? desde, DateTime? hasta, string formato, int idUsuario);
    Task<ProgramacionReporteDto?> ObtenerProgramacionAsync(int idUsuario);
    Task<ProgramacionReporteDto> ProgramarAsync(ProgramacionReporteDto programacion, int idUsuario);
    Task CancelarProgramacionAsync(int idUsuario);
    Task<ResultadoEnvioDto> EnviarAhoraAsync(int idUsuario);
    Task<int> EnviarProgramadosAsync();
}
