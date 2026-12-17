using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Modelos;
using SIGRA.API.Controllers;
using SIGRA.Flujo.Flujos;

namespace SIGRA.Pruebas;

public class TecnicoAlcancePruebas
{
    [Theory]
    [InlineData("Técnico")]
    [InlineData("Tecnico")]
    public async Task Inicio_solo_muestra_trabajo_y_alertas_propias(string rol)
    {
        var usuarios = Substitute.For<IUsuarioDA>();
        var permisos = Substitute.For<IRolPermisoDA>();
        var da = Substitute.For<IInicioDA>();
        var alertas = Substitute.For<IAlertasDA>();
        usuarios.ObtenerPorIdAsync(7).Returns(new UsuarioModel { IdRol = 4, NombreRol = rol, Activo = true });
        permisos.ObtenerPorRolAsync(4).Returns(new[] { 2, 3, 4, 7, 8, 10, 11 }
            .Select(m => new PermisoModuloDto { IdModulo = m, Lectura = true }).ToList());
        da.ObtenerIndicadoresAsync(7).Returns(new IndicadoresSistemaDto { BoletasAbiertas = 8, GirasPendientes = 2, ContratosVigentes = 14 });
        alertas.ListarAsync().Returns(new ListadoAlertasDto { Alertas = [
            new() { IdModulo = 2, IdResponsable = 8 },
            new() { IdModulo = 2 },
            new() { IdModulo = 4, IdResponsable = 7 },
            new() { IdModulo = 2, IdResponsable = 7, Clave = "propia" }
        ] });
        var inicio = await new InicioFlujo(da, alertas, usuarios, permisos, TimeProvider.System).ObtenerAsync(7);
        Assert.Equal(8, inicio.Boletas!.Abiertas);
        Assert.Equal(2, inicio.Giras!.Pendientes);
        Assert.Equal("propia", Assert.Single(inicio.Pendientes).Clave);
        Assert.Equal(1, inicio.TotalPendientes);
        Assert.Null(inicio.Contratos);
        Assert.Null(inicio.Facturacion);
        Assert.Null(inicio.Clientes);
        Assert.Null(inicio.Frecuencias);
    }

    private readonly IAlquilerFlujo flujo = Substitute.For<IAlquilerFlujo>();
    private AlquilerController Api(string rol = "Técnico")
    {
        var api = new AlquilerController(flujo);
        api.ControllerContext.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "7"), new Claim(ClaimTypes.Role, rol)]))
        };
        return api;
    }

    [Fact]
    public async Task No_consulta_la_ficha_comercial_ni_devuelve_accesorios_globales()
    {
        var c = new ContratoDto { IdContrato = 1, CantidadEquipos = 1, Series = "A", MontoMensual = 100 };
        c.EquiposAsignados.Add(new() { IdEquipo = 10, NumeroSerie = "A" });
        flujo.ListarContratosAsync(Arg.Is<FiltroContratosDto>(f => f.IdTecnico == 7)).Returns([c]);
        flujo.ObtenerContratoAsync(1).Returns(new DetalleContratoDto
        {
            Contrato = c, Equipos = [new() { IdEquipo = 10 }, new() { IdEquipo = 11 }],
            Accesorios = [new() { Nombre = "Global" }]
        });
        var api = Api();
        var detalle = Assert.IsType<OkObjectResult>(await api.Contrato(1));
        var json = JsonSerializer.SerializeToElement(detalle.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(10, Assert.Single(json.GetProperty("equipos").EnumerateArray()).GetProperty("idEquipo").GetInt32());
        Assert.False(json.TryGetProperty("accesorios", out _));
        Assert.False(json.TryGetProperty("documentos", out _));
        foreach (var campo in new[] { "montoMensual", "montoCobertura", "vendedor", "penalizacion", "moneda" })
            Assert.False(json.GetProperty("contrato").TryGetProperty(campo, out _));
        await flujo.DidNotReceive().ObtenerContratoAsync(Arg.Any<int>());
        Assert.Equal(403, Assert.IsType<ObjectResult>(await api.Contrato(2)).StatusCode);
    }

    [Fact]
    public async Task No_se_puede_agregar_radio_a_un_contrato_ajeno()
    {
        flujo.ListarContratosAsync(Arg.Any<FiltroContratosDto>()).Returns([]);
        var respuesta = await Api().AgregarRadio(new() { IdContrato = 2 });
        Assert.Equal(403, Assert.IsType<ObjectResult>(respuesta.Result).StatusCode);
        await flujo.DidNotReceive().AgregarRadioAContratoAsync(Arg.Any<AgregarRadioDto>(), Arg.Any<int>());
    }
}
