using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Modelos;
using SIGRA.Flujo.Flujos;

namespace SIGRA.Pruebas;

// AIA-005 a 010: reglas configurables, avisos para los responsables, revisión del administrador y cambio manual de prioridad.
public class AiaFlujoPruebas
{
    private const int Admin = 1, Tecnico = 4, VendedorA = 7, VendedorB = 8;
    private readonly IAiaDA _da = Substitute.For<IAiaDA>();
    private readonly IUsuarioDA _usuarios = Substitute.For<IUsuarioDA>();
    private readonly IRolPermisoDA _permisos = Substitute.For<IRolPermisoDA>();
    private readonly AiaFlujo _flujo;

    public AiaFlujoPruebas()
    {
        _usuarios.ObtenerPorIdAsync(Admin).Returns(new UsuarioModel { IdUsuario = Admin, IdRol = 1, NombreRol = "Administrador del sistema", Activo = true });
        _usuarios.ObtenerPorIdAsync(Tecnico).Returns(new UsuarioModel { IdUsuario = Tecnico, IdRol = 4, NombreRol = "Técnico", Activo = true });
        _usuarios.ObtenerPorIdAsync(VendedorA).Returns(new UsuarioModel { IdUsuario = VendedorA, IdRol = 5, NombreRol = "Vendedor / Ejecutivo de cuenta", Activo = true });
        _usuarios.ObtenerPorIdAsync(VendedorB).Returns(new UsuarioModel { IdUsuario = VendedorB, IdRol = 5, NombreRol = "Vendedor / Ejecutivo de cuenta", Activo = true });
        // El técnico edita boletas (2) y no ve clientes (10); el vendedor solo consulta boletas y edita clientes.
        _permisos.ObtenerPorRolAsync(4).Returns(new List<PermisoModuloDto> { new() { IdModulo = 2, Lectura = true, Edicion = true } });
        _permisos.ObtenerPorRolAsync(5).Returns(new List<PermisoModuloDto>
        {
            new() { IdModulo = 2, Lectura = true }, new() { IdModulo = 10, Lectura = true, Escritura = true, Edicion = true },
        });
        _flujo = new AiaFlujo(_da, _usuarios, _permisos);
    }

    private static AiaSugerenciaDto Aviso(long id, string tipo, int? destino = null, string estado = "Pendiente") =>
        new() { IdSugerencia = id, Tipo = tipo, Estado = estado, IdUsuarioDestino = destino, FechaCreacion = DateTime.UtcNow.AddMinutes(-id) };

    private void AvisosPendientes(params AiaSugerenciaDto[] avisos) =>
        _da.ListarSugerenciasAsync(Arg.Any<FiltroAiaSugerenciasDto>()).Returns(c =>
        {
            var tipo = c.Arg<FiltroAiaSugerenciasDto>().Tipo;
            var items = avisos.Where(a => a.Tipo == tipo).ToList();
            return new PaginaAiaSugerenciasDto { Total = items.Count, Pagina = 1, TamanoPagina = 100, Items = items };
        });

    // ----- Reglas -----

    [Fact]
    public async Task Solo_el_administrador_configura_reglas_y_el_intento_queda_en_el_historial()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.ListarReglasAsync(Tecnico));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.GuardarReglaAsync("FALLAS_REPETIDAS_SERIE", new GuardarAiaReglaDto(), Tecnico));
        await _da.Received().RegistrarAccionAsync("Usuario", "AccesoDenegado", Tecnico, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Denegado", Arg.Any<string?>());
        await _da.DidNotReceiveWithAnyArgs().GuardarReglaAsync(default!, default!, default!, default!, default!, default, default, default);
    }

    [Fact]
    public async Task Guardar_regla_conserva_lo_que_no_se_envia_y_valida_el_formato_de_los_parametros()
    {
        var actual = new AiaReglaDto
        {
            Codigo = "FALLAS_REPETIDAS_SERIE", Condicion = "c", Accion = "a", ResponsableEscalamiento = "Coordinador técnico",
            ParametrosJson = "{\"umbralFallas\":3}", Activa = true,
        };
        _da.ListarReglasAsync().Returns(new List<AiaReglaDto> { actual });
        _da.GuardarReglaAsync(default!, default!, default!, default!, default!, default, default, default).ReturnsForAnyArgs(actual);

        await _flujo.GuardarReglaAsync("fallas_repetidas_serie", new GuardarAiaReglaDto { ParametrosJson = "{\"umbralFallas\":5}", Observacion = "Más tolerante" }, Admin);

        await _da.Received().GuardarReglaAsync("FALLAS_REPETIDAS_SERIE", "c", "a", "Coordinador técnico", "{\"umbralFallas\":5}", true, "Más tolerante", Admin);
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.GuardarReglaAsync("FALLAS_REPETIDAS_SERIE", new GuardarAiaReglaDto { ParametrosJson = "no es json" }, Admin));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.GuardarReglaAsync("NO_EXISTE", new GuardarAiaReglaDto(), Admin));
    }

    // ----- Historial -----

    [Fact]
    public async Task El_historial_valida_rangos_y_limita_el_tamano_de_pagina()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.ConsultarHistorialAsync(new FiltroAiaHistorialDto { Desde = new DateTime(2026, 5, 2), Hasta = new DateTime(2026, 5, 1) }, Admin));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.ConsultarHistorialAsync(new FiltroAiaHistorialDto { ConfianzaMin = 80, ConfianzaMax = 20 }, Admin));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.ConsultarHistorialAsync(new FiltroAiaHistorialDto(), VendedorA));

        _da.ConsultarHistorialAsync(Arg.Any<FiltroAiaHistorialDto>()).Returns(new PaginaAiaHistorialDto());
        await _flujo.ConsultarHistorialAsync(new FiltroAiaHistorialDto { Pagina = 0, TamanoPagina = 5000, Modulo = " IA " }, Admin);
        await _da.Received().ConsultarHistorialAsync(Arg.Is<FiltroAiaHistorialDto>(f => f.Pagina == 1 && f.TamanoPagina == 100 && f.Modulo == "IA"));
    }

    // ----- Avisos -----

    [Fact]
    public async Task Cada_rol_ve_solo_los_avisos_de_los_modulos_que_puede_consultar()
    {
        AvisosPendientes(Aviso(1, "FallaRepetida"), Aviso(2, "ClienteAnomalias", VendedorA), Aviso(3, "ClienteAnomalias", VendedorB));

        // El técnico ve las fallas (boletas) pero no los clientes.
        Assert.Equal(new long[] { 1 }, (await _flujo.ListarAvisosAsync(new FiltroAiaSugerenciasDto(), Tecnico)).Items.Select(a => a.IdSugerencia));
        // El vendedor ve las fallas (puede consultar boletas) y solo los clientes asignados a él.
        Assert.Equal(new long[] { 1, 2 }, (await _flujo.ListarAvisosAsync(new FiltroAiaSugerenciasDto(), VendedorA)).Items.Select(a => a.IdSugerencia).OrderBy(i => i));
        // El administrador los ve todos.
        Assert.Equal(3, (await _flujo.ListarAvisosAsync(new FiltroAiaSugerenciasDto(), Admin)).Total);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.ListarAvisosAsync(new FiltroAiaSugerenciasDto { Tipo = "Clasificacion" }, Admin));
    }

    [Fact]
    public async Task Decidir_una_falla_repetida_exige_decision_y_permiso_de_edicion_en_boletas()
    {
        _da.ObtenerSugerenciaAsync(1).Returns(Aviso(1, "FallaRepetida"));

        // Sin decisión no se puede marcar como atendida.
        await Assert.ThrowsAsync<ValidacionException>(() => _flujo.DecidirAsync(1, new DecidirAiaSugerenciaDto { Estado = "Atendida" }, Tecnico));
        await Assert.ThrowsAsync<ValidacionException>(() =>
            _flujo.DecidirAsync(1, new DecidirAiaSugerenciaDto { Estado = "Atendida", Decision = "Inventada" }, Tecnico));
        // El vendedor solo consulta boletas: puede ver el aviso pero no resolverlo.
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            _flujo.DecidirAsync(1, new DecidirAiaSugerenciaDto { Estado = "Atendida", Decision = "SolicitarBaja" }, VendedorA));

        await _flujo.DecidirAsync(1, new DecidirAiaSugerenciaDto { Estado = "Atendida", Decision = "SolicitarBaja", Motivo = "Falla desde hace meses" }, Tecnico);
        await _da.Received().ResolverSugerenciaAsync(1, "Atendida", Tecnico, "SolicitarBaja", "Falla desde hace meses", null);
    }

    [Fact]
    public async Task Un_vendedor_no_resuelve_avisos_de_clientes_de_otro_vendedor_ni_avisos_ya_resueltos()
    {
        _da.ObtenerSugerenciaAsync(2).Returns(Aviso(2, "ClienteAnomalias", VendedorB));
        _da.ObtenerSugerenciaAsync(3).Returns(Aviso(3, "ClienteAnomalias", VendedorA, "Atendida"));
        var dto = new DecidirAiaSugerenciaDto { Estado = "Atendida", Motivo = "Llamé al cliente" };

        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.DecidirAsync(2, dto, VendedorA));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.DecidirAsync(3, dto, VendedorA));
        await _da.DidNotReceiveWithAnyArgs().ResolverSugerenciaAsync(default, default!, default, default, default, default);
    }

    [Fact]
    public async Task Descartar_un_aviso_exige_el_motivo()
    {
        _da.ObtenerSugerenciaAsync(2).Returns(Aviso(2, "ClienteAnomalias", VendedorA));
        await Assert.ThrowsAsync<ValidacionException>(() => _flujo.DecidirAsync(2, new DecidirAiaSugerenciaDto { Estado = "Rechazada" }, VendedorA));
    }

    // ----- Revisión del administrador -----

    [Fact]
    public async Task Rechazar_en_la_revision_exige_una_explicacion_o_correccion()
    {
        _da.ObtenerSugerenciaAsync(9).Returns(Aviso(9, "Clasificacion"));
        await Assert.ThrowsAsync<ValidacionException>(() => _flujo.RevisarAsync(9, new RevisarAiaSugerenciaDto { Aprobar = false }, Admin));
        await Assert.ThrowsAsync<ValidacionException>(() => _flujo.RevisarAsync(9, new RevisarAiaSugerenciaDto(), Admin));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.RevisarAsync(9, new RevisarAiaSugerenciaDto { Aprobar = true }, Tecnico));

        await _flujo.RevisarAsync(9, new RevisarAiaSugerenciaDto { Aprobar = false, Correccion = "Era un problema de fuente" }, Admin);
        await _da.Received().RevisarSugerenciaAsync(9, false, Admin, "Era un problema de fuente", null);
    }

    // ----- Detecciones -----

    [Fact]
    public async Task Si_una_deteccion_falla_la_otra_se_ejecuta_igual()
    {
        _da.DetectarFallasAsync().Returns<ResultadoReglaDeteccionDto>(_ => throw new InvalidOperationException("sin conexión"));
        _da.DetectarClientesAsync().Returns(new ResultadoReglaDeteccionDto { Candidatos = 2, Nuevos = 1, ReglaActiva = true });

        var r = await _flujo.EjecutarDeteccionesAsync();

        Assert.Null(r.Fallas);
        Assert.Equal(1, r.Clientes!.Nuevos);
        Assert.Single(r.Errores);
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.EjecutarDeteccionesManualAsync(Tecnico));
    }
}

// AIA-006: el cambio manual de prioridad lo hace quien puede atender las alertas del módulo.
public class AlertasPrioridadPruebas
{
    private const int Tecnico = 4, SoloLectura = 6;
    private readonly IAlertasDA _da = Substitute.For<IAlertasDA>();
    private readonly IUsuarioDA _usuarios = Substitute.For<IUsuarioDA>();
    private readonly IRolPermisoDA _permisos = Substitute.For<IRolPermisoDA>();
    private readonly AlertasFlujo _flujo;

    public AlertasPrioridadPruebas()
    {
        _usuarios.ObtenerPorIdAsync(Tecnico).Returns(new UsuarioModel { IdUsuario = Tecnico, IdRol = 4, NombreRol = "Técnico", Activo = true });
        _usuarios.ObtenerPorIdAsync(SoloLectura).Returns(new UsuarioModel { IdUsuario = SoloLectura, IdRol = 6, NombreRol = "Recepcionista", Activo = true });
        _permisos.ObtenerPorRolAsync(4).Returns(new List<PermisoModuloDto> { new() { IdModulo = 5, Lectura = true }, new() { IdModulo = 2, Lectura = true, Edicion = true } });
        _permisos.ObtenerPorRolAsync(6).Returns(new List<PermisoModuloDto> { new() { IdModulo = 5, Lectura = true }, new() { IdModulo = 2, Lectura = true } });
        _da.ListarAsync().Returns(_ => new ListadoAlertasDto
        {
            Alertas = { new AlertaDto { Clave = "BOLETA:1:atrasada", IdModulo = 2, Titulo = "Boleta #1", Urgencia = 3, Puntaje = 80, NivelCalculado = "Alta", Prioridad = "Alta" } },
        });
        _flujo = new AlertasFlujo(_da, _usuarios, _permisos);
    }

    [Fact]
    public async Task Cambiar_la_prioridad_exige_nivel_valido_motivo_y_permiso()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.AjustarPrioridadAsync(new AjustarPrioridadAlertaDto { Clave = "BOLETA:1:atrasada", Nivel = "Urgente", Motivo = "x" }, Tecnico));
        await Assert.ThrowsAsync<ValidacionException>(() =>
            _flujo.AjustarPrioridadAsync(new AjustarPrioridadAlertaDto { Clave = "BOLETA:1:atrasada", Nivel = "Critica" }, Tecnico));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            _flujo.AjustarPrioridadAsync(new AjustarPrioridadAlertaDto { Clave = "BOLETA:1:atrasada", Nivel = "Critica", Motivo = "Cliente clave" }, SoloLectura));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.AjustarPrioridadAsync(new AjustarPrioridadAlertaDto { Clave = "BOLETA:99:atrasada", Nivel = "Critica", Motivo = "x" }, Tecnico));
        await _da.DidNotReceiveWithAnyArgs().AjustarPrioridadAsync(default!, default!, default!, default);

        await _flujo.AjustarPrioridadAsync(new AjustarPrioridadAlertaDto { Clave = "BOLETA:1:atrasada", Nivel = "critica", Motivo = " Cliente clave " }, Tecnico);
        await _da.Received().AjustarPrioridadAsync("BOLETA:1:atrasada", "Critica", "Cliente clave", Tecnico);
    }
}
