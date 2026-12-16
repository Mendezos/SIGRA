using System.Security.Claims;
using SIGRA.Abstracciones.Flujo;

namespace SIGRA.API.Extensions;

/// <summary>
/// Cartera del vendedor: cada vendedor trabaja solo con sus prospectos y clientes (y lo que cuelga de ellos:
/// contactos, cotizaciones, historial). Gerente y administrador ven todo. El filtro se aplica en el servidor,
/// así que la respuesta de la API nunca trae datos de la cartera de otro vendedor.
/// </summary>
public class CarteraVendedor(ICrmProspectosFlujo prospectos, ICrmClientesFlujo clientes)
{
    public const string RolVendedor = "Vendedor / Ejecutivo de cuenta";

    private HashSet<int>? _prospectos;
    private HashSet<int>? _clientes;

    public static bool EsVendedor(ClaimsPrincipal usuario) => usuario.TieneRol(RolVendedor);

    /// <summary>El id del vendedor si quien consulta es vendedor; null si puede ver todo.</summary>
    public static int? Filtro(ClaimsPrincipal usuario) => EsVendedor(usuario) ? usuario.ObtenerIdUsuario() : null;

    public async Task<HashSet<int>> ProspectosAsync(ClaimsPrincipal usuario) =>
        _prospectos ??= (await prospectos.ListarProspectosAsync(null, null, null, null, usuario.ObtenerIdUsuario(), null, null))
            .Select(p => p.IdProspecto).ToHashSet();

    public async Task<HashSet<int>> ClientesAsync(ClaimsPrincipal usuario) =>
        _clientes ??= (await clientes.ListarClientesAsync(null, usuario.ObtenerIdUsuario(), null))
            .Select(c => c.IdCliente).ToHashSet();

    /// <summary>¿Puede el usuario ver o tocar esta empresa? tipo = "Prospecto"/"prospectos" o "Cliente"/"clientes".</summary>
    public async Task<bool> PuedeAsync(ClaimsPrincipal usuario, string? tipo, int idEmpresa)
    {
        if (!EsVendedor(usuario)) return true;
        return (tipo ?? "").StartsWith("prospecto", StringComparison.OrdinalIgnoreCase)
            ? (await ProspectosAsync(usuario)).Contains(idEmpresa)
            : (await ClientesAsync(usuario)).Contains(idEmpresa);
    }
}
