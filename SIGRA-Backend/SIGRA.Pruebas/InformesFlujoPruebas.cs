using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Modelos;
using SIGRA.Flujo.Flujos;
using SIGRA.Flujo.Servicios;

namespace SIGRA.Pruebas;

// Informes generados en el servidor, plazo estimado y código corto de seguimiento.
public class InformesFlujoPruebas
{
    private const int Admin = 1, Tecnico = 4;
    private readonly IInformesDA _da = Substitute.For<IInformesDA>();
    private readonly IUsuarioDA _usuarios = Substitute.For<IUsuarioDA>();
    private readonly IRolPermisoDA _permisos = Substitute.For<IRolPermisoDA>();
    private readonly InformesFlujo _flujo;

    public InformesFlujoPruebas()
    {
        _usuarios.ObtenerPorIdAsync(Admin).Returns(new UsuarioModel { IdUsuario = Admin, IdRol = 1, NombreRol = "Administrador del sistema", Activo = true });
        _usuarios.ObtenerPorIdAsync(Tecnico).Returns(new UsuarioModel { IdUsuario = Tecnico, IdRol = 4, NombreRol = "Técnico", Activo = true });
        _permisos.ObtenerPorRolAsync(4).Returns(new List<PermisoModuloDto> { new() { IdModulo = 2, Lectura = true }, new() { IdModulo = 4, Lectura = true } });
        _da.ConsultarAsync(default!, default, default, default, default).ReturnsForAnyArgs(
            new TablaInformeDto { Columnas = { "Boleta" }, Filas = { new[] { "1" } } });
        _flujo = new InformesFlujo(_da, new ExportacionService(), _usuarios, _permisos, TimeProvider.System);
    }

    private static SolicitudInformeDto Facturacion(DateOnly? desde, DateOnly? hasta) => new() { Clave = "facturacion", Desde = desde, Hasta = hasta };

    [Fact]
    public async Task El_periodo_es_obligatorio_y_no_puede_estar_invertido()
    {
        var falta = await Assert.ThrowsAsync<ValidacionException>(() => _flujo.GenerarAsync(Facturacion(null, null), Admin));
        Assert.Contains("período", falta.Message);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.GenerarAsync(Facturacion(new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1)), Admin));
        await _da.DidNotReceiveWithAnyArgs().GuardarAsync(default, default!, default!, default!, default!, default!);
    }

    [Fact]
    public async Task El_informe_se_genera_y_queda_guardado()
    {
        var archivo = await _flujo.GenerarAsync(Facturacion(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)), Admin);

        Assert.Equal("application/pdf", archivo.TipoContenido);
        await _da.Received(1).GuardarAsync(Admin, "facturacion", "Servicios facturados", "01/01/2026 a 31/01/2026", "PDF", archivo);
    }

    [Fact]
    public async Task Cada_rol_solo_genera_sus_informes()
    {
        var tipos = (await _flujo.TiposAsync(Tecnico)).Select(t => t.Clave).ToList();

        Assert.Contains("mis-tickets", tipos);
        Assert.DoesNotContain("valorizacion", tipos);
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.GenerarAsync(new SolicitudInformeDto { Clave = "valorizacion" }, Tecnico));
    }

    [Fact]
    public async Task Sin_datos_se_explica_en_vez_de_entregar_un_documento_vacio()
    {
        _da.ConsultarAsync(default!, default, default, default, default).ReturnsForAnyArgs(new TablaInformeDto());

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.GenerarAsync(new SolicitudInformeDto { Clave = "frecuencias-vencer" }, Admin));

        Assert.Equal("No hay frecuencias próximas a vencer en el periodo seleccionado", ex.Message);
    }

    [Fact]
    public void El_plazo_estimado_no_puede_estar_en_el_pasado()
    {
        var ahora = new DateTimeOffset(2026, 11, 28, 2, 0, 0, TimeSpan.Zero); // 27/11 a las 8 p. m. en Costa Rica

        Assert.Throws<ReglaNegocioException>(() => ReglasTickets.ValidarPlazo(new DateOnly(2020, 1, 1), ahora));
        ReglasTickets.ValidarPlazo(new DateOnly(2026, 11, 27), ahora);
    }

    [Theory]
    [InlineData("7KQ4-M2XP", "7KQ4-M2XP")]
    [InlineData(" 7kq4m2xp ", "7KQ4-M2XP")]
    [InlineData("3fa85f642eae4180b8fb3a2b6f5c1234", "3fa85f642eae4180b8fb3a2b6f5c1234")]
    [InlineData("BOL-00001", null)]
    [InlineData("", null)]
    public void El_codigo_de_seguimiento_se_acepta_corto_o_completo(string escrito, string? esperado)
        => Assert.Equal(esperado, ReglasTickets.CodigoBuscado(escrito));
}
