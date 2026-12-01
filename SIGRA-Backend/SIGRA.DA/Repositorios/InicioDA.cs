using System.Data;
using Dapper;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.DA.Repositorios;

public class InicioDA(IConexionFactory factory) : IInicioDA
{
    public async Task<IndicadoresSistemaDto> ObtenerIndicadoresAsync()
    {
        using var c = factory.CrearConexion();
        return await c.QuerySingleAsync<IndicadoresSistemaDto>("sp_Inicio_Indicadores", commandType: CommandType.StoredProcedure);
    }
}
