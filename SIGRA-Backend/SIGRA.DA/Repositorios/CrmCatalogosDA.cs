using Dapper;
using System.Data;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.DA.Repositorios;

public class CrmCatalogosDA(IConexionFactory factory) : ICrmCatalogosDA
{
    private static readonly Dictionary<string, string> LlavesConCodigo = new()
    {
        ["Cliente"] = "IdCliente", ["Prospecto"] = "IdProspecto", ["ContactoEmpresa"] = "IdContactoEmpresa",
        ["Cotizacion"] = "IdCotizacion", ["SeguimientoCRM"] = "IdSeguimiento", ["SerieContactoCRM"] = "IdSerie",
        ["RecordatorioBateria"] = "IdRecordatorio", ["InteraccionCRM"] = "IdInteraccion", ["NotaCRM"] = "IdNota",
        ["PlantillaContrato"] = "IdPlantilla"
    };

    public async Task<string> CodigoAsync(string tabla, int id)
    {
        if (!LlavesConCodigo.TryGetValue(tabla, out var llave)) throw new ArgumentException("Tabla sin código propio.", nameof(tabla));
        using var c = factory.CrearConexion();
        return await c.ExecuteScalarAsync<string?>($"SELECT Codigo FROM dbo.[{tabla}] WHERE [{llave}] = @Id", new { Id = id }) ?? string.Empty;
    }

    public async Task<List<CrmEmpresaDto>> ListarEmpresasAsync(string? texto, string? tipo, bool soloActivas)
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<CrmEmpresaDto>("sp_CrmEmpresa_Listar",
            new { Texto = texto, Tipo = tipo, SoloActivas = soloActivas }, commandType: CommandType.StoredProcedure)).ToList();
    }

    public async Task<CrmEmpresaBasicaDto?> ObtenerEmpresaAsync(string tipo, int idEmpresa)
    {
        using var c = factory.CrearConexion();
        return await c.QueryFirstOrDefaultAsync<CrmEmpresaBasicaDto>("sp_CrmEmpresa_Obtener",
            new { Tipo = tipo, IdEmpresa = idEmpresa }, commandType: CommandType.StoredProcedure);
    }

    public async Task<List<CrmContactoCatalogoDto>> ListarContactosAsync(string tipo, int idEmpresa, bool soloActivos)
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<CrmContactoCatalogoDto>("sp_CrmContactoEmpresa_Catalogo",
            new { Tipo = tipo, IdEmpresa = idEmpresa, SoloActivos = soloActivos }, commandType: CommandType.StoredProcedure)).ToList();
    }

    public async Task<List<VendedorDto>> ListarVendedoresAsync()
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<VendedorDto>("sp_Vendedor_Listar", commandType: CommandType.StoredProcedure)).ToList();
    }
}
