using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Modelos;
using SIGRA.Abstracciones.Servicios;
using SIGRA.Flujo.Flujos;

namespace SIGRA.Pruebas;

// El administrador y la gerencia pueden cambiar la contraseña de otra persona; la gerencia nunca la de un administrador.
public class PasswordCuentasFlujoPruebas
{
    private const int Admin = 1, Gerente = 2, Tecnico = 3, Vendedor = 4;
    private const string Valida = "Nueva#Clave2026";

    private readonly IGestionCuentasFlujo _gestion = Substitute.For<IGestionCuentasFlujo>();
    private readonly IUsuarioDA _usuarios = Substitute.For<IUsuarioDA>();
    private readonly IPoliticaSeguridadDA _politicas = Substitute.For<IPoliticaSeguridadDA>();
    private readonly ISesionDA _sesiones = Substitute.For<ISesionDA>();
    private readonly IAuditoriaDA _auditoria = Substitute.For<IAuditoriaDA>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly IEmailService _email = Substitute.For<IEmailService>();
    private readonly PasswordCuentasFlujo _flujo;

    public PasswordCuentasFlujoPruebas()
    {
        Persona(Admin, "Administrador del sistema");
        Persona(Gerente, "Gerente");
        Persona(Tecnico, "Técnico");
        Persona(Vendedor, "Vendedor / Ejecutivo de cuenta");
        _politicas.ObtenerActivaAsync().Returns(new PoliticaSeguridadModel { LongitudMinimaPassword = 8, Activa = true });
        _hasher.Hash(Arg.Any<string>()).Returns("hash-nuevo");

        _flujo = new PasswordCuentasFlujo(_gestion, _usuarios, _politicas, _sesiones, _auditoria, _hasher, _email);
    }

    private void Persona(int id, string rol, bool activo = true) =>
        _usuarios.ObtenerPorIdAsync(id).Returns(new UsuarioModel
        {
            IdUsuario = id, IdRol = id, NombreRol = rol, Nombre = "Persona " + id, Correo = $"p{id}@prueba.cr", Activo = activo,
        });

    [Fact]
    public async Task Administrador_cambia_la_clave_cierra_sesiones_y_deja_bitacora()
    {
        var avisado = await _flujo.CambiarPasswordAsync(Tecnico, new CambiarPasswordCuentaDto { NuevaPassword = Valida }, Admin);

        Assert.True(avisado);
        await _usuarios.Received(1).ActualizarPasswordHashAsync(Tecnico, "hash-nuevo");
        await _usuarios.Received(1).DesbloquearCuentaAsync(Tecnico);
        await _sesiones.Received(1).CerrarTodasDelUsuarioAsync(Tecnico);
        await _auditoria.Received(1).RegistrarAsync(Admin, "Usuarios", "Usuario", Tecnico, "PASSWORD_RESTABLECIDA_ADMIN", Arg.Is<string?>(d => d != null && !d.Contains(Valida)));
    }

    [Fact]
    public async Task Gerente_puede_cambiar_la_clave_de_un_vendedor()
    {
        await _flujo.CambiarPasswordAsync(Vendedor, new CambiarPasswordCuentaDto { NuevaPassword = Valida }, Gerente);

        await _usuarios.Received(1).ActualizarPasswordHashAsync(Vendedor, "hash-nuevo");
    }

    [Fact]
    public async Task Gerente_no_puede_cambiar_la_clave_de_un_administrador()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            _flujo.CambiarPasswordAsync(Admin, new CambiarPasswordCuentaDto { NuevaPassword = Valida }, Gerente));

        await _usuarios.DidNotReceive().ActualizarPasswordHashAsync(Arg.Any<int>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Otros_roles_no_pueden_cambiar_la_clave_de_nadie()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            _flujo.CambiarPasswordAsync(Vendedor, new CambiarPasswordCuentaDto { NuevaPassword = Valida }, Tecnico));

        await _usuarios.DidNotReceive().ActualizarPasswordHashAsync(Arg.Any<int>(), Arg.Any<string>());
    }

    [Fact]
    public async Task No_se_puede_usar_para_la_propia_cuenta()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.CambiarPasswordAsync(Admin, new CambiarPasswordCuentaDto { NuevaPassword = Valida }, Admin));
    }

    [Theory]
    [InlineData("corta1!")]
    [InlineData("sinmayuscula1!")]
    [InlineData("SinNumeros!!")]
    [InlineData("SinEspecial123")]
    public async Task Una_clave_que_no_cumple_la_politica_se_rechaza(string clave)
    {
        await Assert.ThrowsAsync<ValidacionException>(() =>
            _flujo.CambiarPasswordAsync(Tecnico, new CambiarPasswordCuentaDto { NuevaPassword = clave }, Admin));

        await _usuarios.DidNotReceive().ActualizarPasswordHashAsync(Arg.Any<int>(), Arg.Any<string>());
        await _sesiones.DidNotReceive().CerrarTodasDelUsuarioAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task Si_el_correo_falla_la_clave_igual_se_cambia()
    {
        _email.EnviarAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(Task.FromException(new InvalidOperationException("sin SendGrid")));

        var avisado = await _flujo.CambiarPasswordAsync(Tecnico, new CambiarPasswordCuentaDto { NuevaPassword = Valida }, Admin);

        Assert.False(avisado);
        await _usuarios.Received(1).ActualizarPasswordHashAsync(Tecnico, "hash-nuevo");
    }

    [Fact]
    public async Task El_directorio_de_la_gerencia_no_incluye_cedula_ni_salario()
    {
        _gestion.ListarAsync(Arg.Any<FiltroCuentasDto>()).Returns(new PaginaDto<CuentaListadoDto>
        {
            Total = 1,
            Items = [new CuentaListadoDto { IdUsuario = 4, Nombre = "Kim", Correo = "k@x.cr", Rol = "Vendedor", Activo = true }],
        });

        var pagina = await _flujo.ListarDirectorioAsync(new FiltroCuentasDto());

        var fila = Assert.Single(pagina.Items);
        Assert.Equal("Kim", fila.Nombre);
        Assert.DoesNotContain(typeof(CuentaDirectorioDto).GetProperties(), p => p.Name is "Cedula" or "Salario" or "Direccion" or "Bloqueada" or "UltimoAcceso");
    }
}
