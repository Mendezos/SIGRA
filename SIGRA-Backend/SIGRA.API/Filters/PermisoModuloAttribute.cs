using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.API.Extensions;

namespace SIGRA.API.Filters;

/// <summary>
/// Aplica los permisos que el administrador define en "Roles y permisos" (tabla RolPermiso) a un controlador o endpoint.
/// La acción se deduce del verbo HTTP: GET = Lectura, POST = Escritura, PUT/PATCH = Edición, DELETE = Eliminación.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class PermisoModuloAttribute(int idModulo) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (http.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var usuarios = http.RequestServices.GetRequiredService<IUsuarioDA>();
        var permisos = http.RequestServices.GetRequiredService<IRolPermisoDA>();

        var usuario = await usuarios.ObtenerPorIdAsync(http.User.ObtenerIdUsuario());
        if (usuario is null || !usuario.Activo)
        {
            context.Result = new ObjectResult(new { mensaje = "Acceso denegado: su rol no tiene permiso para realizar esta acción." }) { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        var permiso = (await permisos.ObtenerPorRolAsync(usuario.IdRol)).FirstOrDefault(p => p.IdModulo == idModulo);
        var permitido = permiso is not null && http.Request.Method.ToUpperInvariant() switch
        {
            "GET" or "HEAD" or "OPTIONS" => permiso.Lectura,
            "POST" => permiso.Escritura,
            "PUT" or "PATCH" => permiso.Edicion,
            "DELETE" => permiso.Eliminacion,
            _ => false
        };

        if (!permitido)
            context.Result = new ObjectResult(new { mensaje = "Su rol no tiene permiso para esta acción en este módulo." }) { StatusCode = StatusCodes.Status403Forbidden };
    }
}

/// <summary>
/// Restringe un endpoint a ciertos roles (lista separada por comas). Compara ignorando mayúsculas y tildes,
/// para que "Técnico" y "Tecnico" se traten igual en cualquier base de datos.
/// Las reglas fijas aplican a los roles base de Radifax. Un rol creado por el administrador en "Roles y permisos"
/// se rige solo por la matriz de permisos del módulo (<see cref="PermisoModuloAttribute"/>), salvo en los endpoints
/// marcados como <see cref="Estricto"/>, que dependen de la función real de la persona (por ejemplo, el técnico de campo).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class RolesPermitidosAttribute(string roles) : Attribute, IAuthorizationFilter, IOrderedFilter
{
    public int Order { get; set; }
    public string MensajeDenegado { get; set; } = "Su rol no tiene acceso a esta función.";

    /// <summary>Si es verdadero, la regla también aplica a los roles creados por el administrador.</summary>
    public bool Estricto { get; set; }

    private readonly HashSet<string> _roles = roles
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(NormalizadorRoles.Normalizar)
        .ToHashSet();

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        if (!Estricto && NormalizadorRoles.EsRolPersonalizado(user))
            return;

        if (!user.TieneAlgunRol(_roles))
        {
            context.Result = new ObjectResult(new { mensaje = MensajeDenegado }) { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}

public static class NormalizadorRoles
{
    /// <summary>Roles que trae el sistema (sembrados en la base). Cualquier otro rol lo creó el administrador.</summary>
    public static readonly IReadOnlySet<string> RolesBase = new[]
    {
        "Administrador del sistema",
        "Gerente",
        "Coordinador técnico",
        "Técnico",
        "Vendedor / Ejecutivo de cuenta",
        "Recepcionista",
    }.Select(Normalizar).ToHashSet();

    /// <summary>La persona tiene rol y ninguno de ellos es un rol base.</summary>
    public static bool EsRolPersonalizado(System.Security.Claims.ClaimsPrincipal usuario)
    {
        var roles = usuario.Claims
            .Where(c => c.Type == System.Security.Claims.ClaimTypes.Role || c.Type == "role")
            .Select(c => Normalizar(c.Value))
            .ToList();
        return roles.Count > 0 && roles.All(r => !RolesBase.Contains(r));
    }

    public static string Normalizar(string texto)
    {
        var descompuesto = texto.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        }

        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
