using System.Text;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Servicios;
using SIGRA.Flujo.Utilidades;

namespace SIGRA.Flujo.Flujos;

public class PasswordCuentasFlujo : IPasswordCuentasFlujo
{
    private const string RolAdministrador = "Administrador del sistema";
    private const string RolGerente = "Gerente";

    private readonly IGestionCuentasFlujo _gestion;
    private readonly IUsuarioDA _usuarios;
    private readonly IPoliticaSeguridadDA _politicas;
    private readonly ISesionDA _sesiones;
    private readonly IAuditoriaDA _auditoria;
    private readonly IPasswordHasher _hasher;
    private readonly IEmailService _email;

    public PasswordCuentasFlujo(
        IGestionCuentasFlujo gestion, IUsuarioDA usuarios, IPoliticaSeguridadDA politicas,
        ISesionDA sesiones, IAuditoriaDA auditoria, IPasswordHasher hasher, IEmailService email)
    {
        _gestion = gestion;
        _usuarios = usuarios;
        _politicas = politicas;
        _sesiones = sesiones;
        _auditoria = auditoria;
        _hasher = hasher;
        _email = email;
    }

    public async Task<PaginaDto<CuentaDirectorioDto>> ListarDirectorioAsync(FiltroCuentasDto filtro)
    {
        var pagina = await _gestion.ListarAsync(filtro);

        return new PaginaDto<CuentaDirectorioDto>
        {
            Total = pagina.Total,
            Pagina = pagina.Pagina,
            TamanoPagina = pagina.TamanoPagina,
            Items = pagina.Items.Select(c => new CuentaDirectorioDto
            {
                IdUsuario = c.IdUsuario,
                Nombre = c.Nombre,
                Correo = c.Correo,
                Rol = c.Rol,
                Activo = c.Activo,
                Bloqueada = c.Bloqueada,
                UltimoAcceso = c.UltimoAcceso,
            }).ToList(),
        };
    }

    public async Task<bool> CambiarPasswordAsync(int idUsuario, CambiarPasswordCuentaDto dto, int idAutor)
    {
        if (idUsuario <= 0)
            throw new ReglaNegocioException("Seleccione una cuenta válida.");

        var autor = await _usuarios.ObtenerPorIdAsync(idAutor);
        if (autor is null || !autor.Activo || (autor.NombreRol != RolAdministrador && autor.NombreRol != RolGerente))
            throw new AccesoDenegadoException("Solo el administrador o la gerencia pueden cambiar la contraseña de otra persona.");

        var objetivo = await _usuarios.ObtenerPorIdAsync(idUsuario)
            ?? throw new ReglaNegocioException("La cuenta no existe.");

        if (objetivo.IdUsuario == autor.IdUsuario)
            throw new ReglaNegocioException("Para cambiar su propia contraseña use la opción de su perfil.");

        // La gerencia no puede tomar el control de una cuenta de administración.
        if (autor.NombreRol == RolGerente && objetivo.NombreRol == RolAdministrador)
            throw new AccesoDenegadoException("La gerencia no puede cambiar la contraseña de un administrador del sistema.");

        var password = dto.NuevaPassword ?? "";
        var politica = await _politicas.ObtenerActivaAsync()
            ?? throw new ReglaNegocioException("No hay una política de seguridad configurada.");

        var errores = PoliticaPasswordValidador.Validar(password, politica.LongitudMinimaPassword);
        if (Encoding.UTF8.GetByteCount(password) > 72)
            errores.Add("La contraseña no puede superar 72 bytes en UTF-8.");
        if (errores.Count > 0)
            throw new ValidacionException("La contraseña no cumple los requisitos.", errores);

        await _usuarios.ActualizarPasswordHashAsync(objetivo.IdUsuario, _hasher.Hash(password));
        // Si la cuenta estaba bloqueada por intentos fallidos, también se libera: la persona va a entrar con la clave nueva.
        await _usuarios.DesbloquearCuentaAsync(objetivo.IdUsuario);
        await _sesiones.CerrarTodasDelUsuarioAsync(objetivo.IdUsuario);
        await _auditoria.RegistrarAsync(
            idAutor, "Usuarios", "Usuario", objetivo.IdUsuario, "PASSWORD_RESTABLECIDA_ADMIN",
            $"{autor.Nombre} ({autor.NombreRol}) cambió la contraseña de {objetivo.Nombre}. Se cerraron sus sesiones.");

        // El correo nunca lleva la contraseña: solo avisa que cambió y que debe cambiarla al entrar.
        try
        {
            var cuerpo = $"<p>Hola {objetivo.Nombre},</p><p>{autor.Nombre} cambió su contraseña de SIGRA. Si no esperaba este cambio, avise a Administración.</p><p>Le recomendamos cambiarla desde su perfil al iniciar sesión.</p>";
            await _email.EnviarAsync(objetivo.Correo, objetivo.Nombre, "Su contraseña de SIGRA fue cambiada", cuerpo);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
