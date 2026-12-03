using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Interfaces.InterfacesDA;

public interface IAiaConsultaDA
{
    /// <summary>
    /// Ejecuta un procedimiento de consulta del catálogo (sp_AiaLectura_*, solo lectura) y devuelve sus filas.
    /// El nombre del procedimiento sale del catálogo, nunca del usuario ni del modelo; aun así se valida el formato.
    /// </summary>
    Task<List<Dictionary<string, object?>>> EjecutarAsync(string procedimiento, IReadOnlyDictionary<string, object?> parametros);
}
