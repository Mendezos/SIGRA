using System.Data;
using System.Text.RegularExpressions;
using Dapper;
using Microsoft.Data.SqlClient;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.DA.Repositorios;

// AIA-001: ejecuta las consultas de solo lectura del catálogo del asistente (procedimientos sp_AiaLectura_*).
public partial class AiaConsultaDA(IConexionFactory factory) : IAiaConsultaDA
{
    private const int CodigoReglaNegocio = 50001;

    // Defensa adicional: solo se ejecutan procedimientos con este formato de nombre, aunque el catálogo ya los fija.
    [GeneratedRegex("^sp_AiaLectura_[A-Za-z]+$")]
    private static partial Regex NombreValido();

    public async Task<List<Dictionary<string, object?>>> EjecutarAsync(string procedimiento, IReadOnlyDictionary<string, object?> parametros)
    {
        if (!NombreValido().IsMatch(procedimiento))
            throw new InvalidOperationException("El procedimiento de consulta no pertenece al catálogo del asistente.");

        var dinamicos = new DynamicParameters();
        foreach (var (nombre, valor) in parametros) dinamicos.Add(nombre, valor);

        try
        {
            using var c = factory.CrearConexion();
            var filas = await c.QueryAsync(procedimiento, dinamicos, commandType: CommandType.StoredProcedure, commandTimeout: 20);
            return filas.Select(f => ((IDictionary<string, object>)f).ToDictionary(p => p.Key, p => (object?)p.Value)).ToList();
        }
        catch (SqlException ex) when (ex.Number == CodigoReglaNegocio) { throw new ReglaNegocioException(ex.Message); }
    }
}
