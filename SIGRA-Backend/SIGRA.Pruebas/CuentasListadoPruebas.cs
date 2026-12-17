using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.API.Controllers;
using SIGRA.API.Filters;

namespace SIGRA.Pruebas;

public class CuentasListadoPruebas
{
    [Fact]
    public async Task Listado_conserva_paginacion_y_solo_expone_cuatro_campos()
    {
        var gestion = Substitute.For<IGestionCuentasFlujo>();
        gestion.ListarAsync(Arg.Any<FiltroCuentasDto>()).Returns(new PaginaDto<CuentaListadoDto>
        {
            Pagina = 2, TamanoPagina = 10, Total = 11,
            Items = [new() { IdUsuario = 7, Nombre = "Ana", Correo = "ana@example.org", Rol = "Técnico", Activo = false }]
        });
        var api = new CuentasController(Substitute.For<ICuentaFlujo>(), gestion);
        var resultado = Assert.IsType<OkObjectResult>(await api.Listar(new() { Pagina = 2 }));
        var pagina = JsonSerializer.SerializeToElement(resultado.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(2, pagina.GetProperty("pagina").GetInt32());
        Assert.Equal(10, pagina.GetProperty("tamanoPagina").GetInt32());
        Assert.Equal(11, pagina.GetProperty("total").GetInt32());
        var fila = Assert.Single(pagina.GetProperty("items").EnumerateArray());
        Assert.Equal(new[] { "activo", "correo", "nombre", "rol" }, fila.EnumerateObject().Select(p => p.Name).Order());
        Assert.False(fila.GetProperty("activo").GetBoolean());
    }

    [Fact]
    public async Task Detalle_resuelve_una_sola_cuenta_por_correo_y_conserva_su_id()
    {
        var gestion = Substitute.For<IGestionCuentasFlujo>();
        gestion.ObtenerPorCorreoAsync("ana+qa@example.org").Returns(new CuentaDto { IdUsuario = 7, Bloqueada = true });
        var api = new CuentasController(Substitute.For<ICuentaFlujo>(), gestion);
        var resultado = Assert.IsType<OkObjectResult>(await api.Detalle("ana%2Bqa%40example.org"));
        var ficha = Assert.IsType<CuentaDto>(resultado.Value);
        Assert.Equal(7, ficha.IdUsuario);
        Assert.True(ficha.Bloqueada);
        Assert.IsType<NotFoundObjectResult>(await api.Detalle("ausente%40example.org"));
        Assert.IsType<BadRequestResult>(await api.Detalle(""));
    }

    [Theory]
    [InlineData(nameof(CuentasController.Detalle))]
    [InlineData(nameof(CuentasController.Obtener))]
    public void Ambas_fichas_exigen_lectura_y_prohiben_cache(string metodo)
    {
        var atributos = typeof(CuentasController).GetMethod(metodo)!.GetCustomAttributesData();
        Assert.Contains(atributos, a => a.AttributeType == typeof(PermisoCuentasAttribute)
            && Equals(a.ConstructorArguments[0].Value, "Lectura"));
        Assert.Contains(atributos, a => a.AttributeType == typeof(ResponseCacheAttribute)
            && a.NamedArguments.Any(p => p.MemberName == "NoStore" && Equals(p.TypedValue.Value, true)));
    }
}
