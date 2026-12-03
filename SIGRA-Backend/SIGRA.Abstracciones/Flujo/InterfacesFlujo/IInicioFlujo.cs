using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Flujo;

public interface IInicioFlujo
{
    Task<InicioDto> ObtenerAsync(int idUsuario);
}

public interface IInformesFlujo
{
    Task<List<TipoInformeDto>> TiposAsync(int idUsuario);
    Task<TablaInformeDto> VerAsync(SolicitudInformeDto solicitud, int idUsuario);
    Task<ArchivoExportadoDto> GenerarAsync(SolicitudInformeDto solicitud, int idUsuario);
    Task<List<InformeGeneradoDto>> ListarAsync(int idUsuario);
    Task<ArchivoExportadoDto> DescargarAsync(int idInforme, int idUsuario);
}
