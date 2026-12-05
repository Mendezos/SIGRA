using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using SIGRA.API.Filters;

namespace SIGRA.Pruebas;

public class RolesPermitidosPruebas
{
    private static AuthorizationFilterContext Contexto(params string[] roles)
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                roles.Select(r => new Claim(ClaimTypes.Role, r)).Append(new Claim(ClaimTypes.NameIdentifier, "7")), "prueba")),
        };
        return new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
    }

    private static int? Estado(AuthorizationFilterContext contexto) => contexto.Result switch
    {
        null => null,
        StatusCodeResult r => r.StatusCode,
        ObjectResult r => r.StatusCode,
        _ => -1,
    };

    [Fact]
    public void Un_rol_base_dentro_de_la_lista_pasa()
    {
        var contexto = Contexto("Técnico");
        new RolesPermitidosAttribute("Administrador del sistema,Tecnico").OnAuthorization(contexto);
        Assert.Null(contexto.Result);
    }

    [Fact]
    public void Un_rol_base_fuera_de_la_lista_se_rechaza()
    {
        var contexto = Contexto("Recepcionista");
        new RolesPermitidosAttribute("Administrador del sistema,Tecnico").OnAuthorization(contexto);
        Assert.Equal(403, Estado(contexto));
    }

    [Fact]
    public void Un_rol_creado_por_el_administrador_se_rige_solo_por_la_matriz_de_permisos()
    {
        var contexto = Contexto("Auditor externo");
        new RolesPermitidosAttribute("Administrador del sistema,Tecnico").OnAuthorization(contexto);
        Assert.Null(contexto.Result);
    }

    [Fact]
    public void En_un_endpoint_estricto_el_rol_creado_por_el_administrador_se_rechaza()
    {
        var contexto = Contexto("Auditor externo");
        new RolesPermitidosAttribute("Tecnico") { Estricto = true }.OnAuthorization(contexto);
        Assert.Equal(403, Estado(contexto));
    }

    [Fact]
    public void Sin_sesion_responde_401()
    {
        var http = new DefaultHttpContext();
        var contexto = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
        new RolesPermitidosAttribute("Tecnico").OnAuthorization(contexto);
        Assert.Equal(401, Estado(contexto));
    }

    [Theory]
    [InlineData("Técnico", true)]
    [InlineData("tecnico", true)]
    [InlineData("Recepcionista", true)]
    [InlineData("Auditor externo", false)]
    public void Los_roles_base_se_reconocen_sin_importar_mayusculas_ni_tildes(string rol, bool esBase)
    {
        var contexto = Contexto(rol);
        Assert.Equal(!esBase, NormalizadorRoles.EsRolPersonalizado(contexto.HttpContext.User));
    }
}
