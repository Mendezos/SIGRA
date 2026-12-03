using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Servicios;

public interface IExportacionService
{
    ArchivoExportadoDto Tabla(string titulo, IReadOnlyList<string> columnas, IReadOnlyList<IReadOnlyList<string>> filas, string formato, string nombre);
    ArchivoExportadoDto Comprobante(TicketDetalleDto original, bool copia = false);
    // Varias secciones: en Excel una hoja por sección; en PDF una tras otra, con sus gráficos.
    ArchivoExportadoDto Reporte(string titulo, string subtitulo, IReadOnlyList<SeccionReporteDto> secciones, string formato, string nombre);
}

public interface ICorreosPendientesService
{
    Task<bool> EnviarAhoraAsync(long? idCorreo = null);
}
