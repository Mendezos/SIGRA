using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.Flujo.Servicios;

// Rol y permisos de lectura de quien consulta, para pantallas que reúnen datos de varios módulos.
public record AccesoUsuario(string Rol, bool Admin, IReadOnlySet<int> Lectura)
{
    public bool Puede(params int[] modulos) => Admin || modulos.Any(Lectura.Contains);

    public static async Task<AccesoUsuario> ObtenerAsync(IUsuarioDA usuarios, IRolPermisoDA permisos, int idUsuario)
    {
        var u = await usuarios.ObtenerPorIdAsync(idUsuario) ?? throw new AccesoDenegadoException("La cuenta ya no está activa.");
        var admin = string.Equals(u.NombreRol, "Administrador del sistema", StringComparison.OrdinalIgnoreCase);
        var lista = admin ? new List<PermisoModuloDto>() : await permisos.ObtenerPorRolAsync(u.IdRol);
        return new AccesoUsuario(u.NombreRol, admin, lista.Where(p => p.Lectura).Select(p => p.IdModulo).ToHashSet());
    }
}
