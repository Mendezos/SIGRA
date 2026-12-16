using System.Data;
using Dapper;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.DA.Repositorios;

public class InicioDA(IConexionFactory factory) : IInicioDA
{
    public async Task<IndicadoresSistemaDto> ObtenerIndicadoresAsync(int? idTecnico = null)
    {
        using var c = factory.CrearConexion();
        return await c.QuerySingleAsync<IndicadoresSistemaDto>("sp_Inicio_Indicadores", new { IdTecnico = idTecnico }, commandType: CommandType.StoredProcedure);
    }
}
