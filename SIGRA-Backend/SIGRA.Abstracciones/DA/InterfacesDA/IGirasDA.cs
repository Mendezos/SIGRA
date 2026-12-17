using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Interfaces.InterfacesDA;

public interface IGirasDA
{
    Task<string?> CodigoAsync(int idGira);
    Task<List<OpcionGiraDto>> TecnicosAsync();
    Task<List<OpcionGiraDto>> VehiculosAsync();
    Task CrearVehiculoAsync(CrearVehiculoGiraDto vehiculo, int idUsuario);
    Task<List<GiraListadoDto>> ListarAsync(int idUsuario, bool soloAsignadas, bool historial);
    Task<int> CrearAsync(CrearGiraDto dto, int idCoordinador);
    Task<List<InstalacionPreviaGiraDto>> HistorialInstalacionesAsync(decimal latitud, decimal longitud);
    Task CancelarAsync(int idGira, int idUsuario, string motivo);
    Task<List<OpcionGiraDto>> ClientesAsync();
    Task<List<OpcionGiraDto>> TecnicosGiraAsync(int idGira);
    Task<List<ParadaGiraDto>> ParadasAsync(int idGira, int idUsuario, bool soloAsignadas);
    Task AgregarClienteAsync(int idGira, AgregarClienteGiraDto dto, int idUsuario);
    Task OrdenarParadasAsync(int idGira, List<int> paradas, int idUsuario);
    Task QuitarClienteAsync(int idGira, int idGiraCliente, int idUsuario);
    Task<List<ChecklistGiraDto>> ChecklistAsync(int idGira, int idUsuario, bool soloAsignadas);
    Task OperacionTecnicoAsync(int idGira, int idUsuario, OperacionTecnicoGiraDto dto);
    Task CerrarAsync(int idGira, int idUsuario, CerrarGiraDto dto);
    Task<List<BoletaFuenteResumenGiraDto>> ObtenerBoletasResumenAsync(int idGira, CancellationToken cancelacion);
    Task GuardarResumenEjecutivoAsync(int idGira, ResumenEjecutivoGiraDto resumen, CancellationToken cancelacion);
    Task<ResumenEjecutivoGiraDto?> ObtenerResumenEjecutivoAsync(int idGira, CancellationToken cancelacion);
    Task<int> CrearExpressAsync(CrearGiraExpressDto dto, int idUsuario);
    Task FormalizarExpressAsync(int idGira, FormalizarGiraExpressDto dto, int idUsuario);
    Task<List<OpcionGiraDto>> EquiposAsync();
    Task ActualizarEquiposAsync(int idGira, int idGiraCliente, int idUsuario, ActualizarEquiposGiraDto dto);
    Task<List<VentaGiraDto>> VentasAsync(int? idGira);
    Task<List<BoletaPendienteGiraDto>> BoletasPendientesAsync(int idUsuario, bool soloAsignadas);
    Task<List<AuditoriaGiraDto>> AuditoriaAsync(FiltroAuditoriaGirasDto filtro);
    Task<AvisoGiraDto?> DatosAvisoAsync(int idGira);
    Task<ConfiguracionGirasDto> ConfiguracionAsync();
    Task GuardarConfiguracionAsync(int minutos, int idUsuario);
    Task GuardarCoordenadasAsync(int idGira, int idGiraCliente, int idUsuario, CoordenadasGiraDto dto);
}
