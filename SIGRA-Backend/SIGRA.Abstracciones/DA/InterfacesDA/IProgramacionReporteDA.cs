using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Interfaces.InterfacesDA;

public interface IProgramacionReporteDA
{
    Task<ProgramacionReporteDto?> ObtenerAsync(int idUsuario);
    Task GuardarAsync(ProgramacionReporteDto programacion);
    Task EliminarAsync(int idUsuario);
    Task<List<ProgramacionReporteDto>> PendientesAsync(int diaSemana, DateTime hoy);
    Task MarcarEnviadoAsync(int idUsuario, DateTime hoy);
}
