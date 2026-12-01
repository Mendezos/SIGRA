using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Servicios;
using SIGRA.Flujo.Flujos;

namespace SIGRA.Pruebas;

public class AlquilerFlujoPruebas
{
    private readonly IAlquilerDA _alquilerDA = Substitute.For<IAlquilerDA>();
    private readonly IInventarioDA _inventarioDA = Substitute.For<IInventarioDA>();
    private readonly IAuditoriaDA _auditoriaDA = Substitute.For<IAuditoriaDA>();
    private readonly IEmailService _email = Substitute.For<IEmailService>();
    private readonly IPlantillaContratoDA _plantillaDA = Substitute.For<IPlantillaContratoDA>();
    private readonly INotificacionesDA _notificaciones = Substitute.For<INotificacionesDA>();
    private readonly AlquilerFlujo _flujo;

    public AlquilerFlujoPruebas()
    {
        _plantillaDA.ObtenerAsync(1, null).Returns(new DetallePlantillaContratoDto { Id = 1, Activa = true, VersionActual = 1 });
        _flujo = new AlquilerFlujo(_alquilerDA, _inventarioDA, _auditoriaDA, _email, _plantillaDA, _notificaciones, NullLogger<AlquilerFlujo>.Instance);
    }

    private static EquipoDetalleDto Equipo(string serie, string estado = "Disponible", bool porCantidad = false) => new()
    {
        IdEquipo = 1,
        NumeroSerie = serie,
        Estado = estado,
        ManejaCantidad = porCantidad,
        Categoria = "Radio portátil"
    };

    private static ContratoDto Contrato(string estado, DateTime? vence = null, int? vendedor = 6) => new()
    {
        IdContrato = 3,
        Empresa = "Hotel Los Sueños",
        Estado = estado,
        EstadoRegistrado = estado is "Cancelado" or "Vencido" ? estado : "Activo",
        FechaInicio = FechaCostaRica.Hoy.AddYears(-1),
        FechaVencimiento = vence ?? FechaCostaRica.Hoy.AddDays(20),
        MontoMensual = 85000,
        Moneda = "CRC",
        IdVendedor = vendedor
    };

    private static RegistrarContratoDto ContratoValido() => new()
    {
        Empresa = "Hotel Los Sueños",
        Contacto = "Laura Vargas",
        Telefono = "8888-1111",
        Correo = "laura@hotel.example",
        Direccion = "Jacó, Puntarenas",
        IdPlantilla = 1,
        FechaInicio = FechaCostaRica.Hoy,
        FechaVencimiento = FechaCostaRica.Hoy.AddYears(1),
        MontoMensual = 50000,
        Moneda = "CRC",
        IdVendedor = 6,
        Series = new List<string> { "SN-1" }
    };

    // ---------- CARR-002: registrar contrato ----------
    [Fact]
    public async Task RegistrarContrato_sin_campos_obligatorios_lista_los_faltantes()
    {
        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _flujo.RegistrarContratoAsync(new RegistrarContratoDto(), null, 1));

        Assert.Equal("Debe completar los campos obligatorios para registrar el contrato.", ex.Message);
        Assert.Contains("Empresa cliente", ex.Errores);
        Assert.Contains("Precio mensual", ex.Errores);
        Assert.Contains("Plantilla de contrato", ex.Errores);
        Assert.Contains("Fecha de inicio", ex.Errores);
    }

    // Corrección de la profesora (12 de noviembre): la cobertura de mantenimiento y reparación se cobra como un monto adicional.
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task RegistrarContrato_con_cobertura_exige_un_monto_adicional_mayor_a_cero(int? monto)
    {
        var dto = ContratoValido();
        dto.CubreReparaciones = true;
        dto.MontoCobertura = monto;

        var ex = await Assert.ThrowsAsync<ValidacionException>(() => _flujo.RegistrarContratoAsync(dto, null, 1));

        Assert.Contains("Monto adicional de la cobertura", ex.Errores);
        await _alquilerDA.DidNotReceiveWithAnyArgs().InsertarContratoAsync(default!, default!, default!, default);
    }

    [Fact]
    public async Task RegistrarContrato_con_vencimiento_igual_al_inicio_se_rechaza()
    {
        var dto = ContratoValido();
        dto.FechaVencimiento = dto.FechaInicio;

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.RegistrarContratoAsync(dto, null, 1));

        Assert.Equal("La fecha de vencimiento debe ser posterior a la fecha de inicio del contrato.", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task RegistrarContrato_con_monto_no_positivo_se_rechaza(double monto)
    {
        var dto = ContratoValido();
        dto.MontoMensual = (decimal)monto;

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.RegistrarContratoAsync(dto, null, 1));

        Assert.Equal("El precio mensual debe ser un valor numérico mayor a cero.", ex.Message);
    }

    [Fact]
    public async Task RegistrarContrato_con_moneda_no_permitida_se_rechaza()
    {
        var dto = ContratoValido();
        dto.Moneda = "EUR";

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.RegistrarContratoAsync(dto, null, 1));

        Assert.Contains("moneda", ex.Message);
    }

    [Fact]
    public async Task RegistrarContrato_con_serie_repetida_identifica_el_equipo()
    {
        var dto = ContratoValido();
        dto.Series = new List<string> { "SN-1", "sn-1" };

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.RegistrarContratoAsync(dto, null, 1));

        Assert.Contains("SN-1", ex.Message);
        Assert.Contains("más de una vez", ex.Message);
    }

    [Fact]
    public async Task RegistrarContrato_con_plantilla_inactiva_se_rechaza()
    {
        _plantillaDA.ObtenerAsync(1, null).Returns(new DetallePlantillaContratoDto { Id = 1, Activa = false, VersionActual = 1 });

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.RegistrarContratoAsync(ContratoValido(), null, 1));

        Assert.Contains("inactiva", ex.Message);
    }

    [Fact]
    public async Task RegistrarContrato_con_serie_inexistente_indica_que_no_existe()
    {
        _inventarioDA.ObtenerEquipoAsync(null, "SN-1").Returns((EquipoDetalleDto?)null);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.RegistrarContratoAsync(ContratoValido(), null, 1));

        Assert.Contains("no existe en el inventario", ex.Message);
        await _alquilerDA.DidNotReceiveWithAnyArgs().InsertarContratoAsync(default!, default!, default!, default);
    }

    [Theory]
    [InlineData("Alquilado")]
    [InlineData("En mantenimiento")]
    [InlineData("En reparación")]
    [InlineData("Dado de baja")]
    public async Task RegistrarContrato_con_equipo_no_disponible_se_rechaza(string estado)
    {
        _inventarioDA.ObtenerEquipoAsync(null, "SN-1").Returns(Equipo("SN-1", estado));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.RegistrarContratoAsync(ContratoValido(), null, 1));

        Assert.Contains("no se encuentra disponible", ex.Message);
        Assert.Contains(estado, ex.Message);
    }

    [Fact]
    public async Task RegistrarContrato_valido_guarda_y_deja_bitacora()
    {
        _inventarioDA.ObtenerEquipoAsync(null, "SN-1").Returns(Equipo("SN-1"));
        _alquilerDA.InsertarContratoAsync(default!, default!, default!, default).ReturnsForAnyArgs(3);
        _alquilerDA.ObtenerContratoAsync(3).Returns(Contrato("Activo"));
        _alquilerDA.ListarEquiposDeContratoAsync(3).Returns(new List<ContratoEquipoDto> { new() { IdEquipo = 1, NumeroSerie = "SN-1" } });
        _alquilerDA.ListarAccesoriosDeContratoAsync(3).Returns(new List<ContratoAccesorioDto>());

        var detalle = await _flujo.RegistrarContratoAsync(ContratoValido(), 6, 6);

        Assert.Equal(3, detalle.Contrato.IdContrato);
        await _auditoriaDA.Received(1).RegistrarAsync(6, "Alquiler", "Contrato", 3, "CONTRATO_REGISTRADO", Arg.Any<string?>());
    }

    // ---------- GCFS-007 y GCFS-008: editar y activar un borrador ----------
    private static ContratoDto Borrador(DateTime? inicio = null) => new()
    {
        IdContrato = 3,
        Empresa = "Hotel Los Sueños",
        Estado = "Borrador",
        EstadoRegistrado = "Borrador",
        FechaInicio = inicio ?? FechaCostaRica.Hoy.AddDays(10),
        FechaVencimiento = FechaCostaRica.Hoy.AddYears(1),
        MontoMensual = 85000,
        Moneda = "CRC",
        IdVendedor = 6
    };

    private static readonly byte[] Pdf = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 contrato firmado");

    [Fact]
    public async Task Editar_un_contrato_activo_se_rechaza_y_ofrece_la_renovacion()
    {
        PrepararContrato(Contrato("Activo", FechaCostaRica.Hoy.AddDays(200)));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.EditarContratoAsync(3, ContratoValido(), 6, true));

        Assert.Contains("no se puede editar directamente", ex.Message);
        Assert.Contains("renovación", ex.Message);
    }

    [Fact]
    public async Task Activar_sin_documento_mantiene_el_borrador()
    {
        PrepararContrato(Borrador());

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.ActivarContratoAsync(3, FechaCostaRica.Hoy, null, null, null, 6, true));

        Assert.Contains("Adjunte el documento firmado", ex.Message);
        await _alquilerDA.DidNotReceiveWithAnyArgs().ActivarContratoAsync(default, default, default, default!, default!, default);
    }

    [Theory]
    [InlineData("contrato.docx")]
    [InlineData("contrato")]
    public async Task Activar_con_un_archivo_que_no_es_pdf_se_rechaza(string nombre)
    {
        PrepararContrato(Borrador());

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.ActivarContratoAsync(3, FechaCostaRica.Hoy, null, nombre, Pdf, 6, true));

        Assert.Contains("solo se aceptan documentos PDF", ex.Message);
    }

    [Fact]
    public async Task Activar_con_extension_pdf_pero_contenido_distinto_se_rechaza()
    {
        PrepararContrato(Borrador());

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.ActivarContratoAsync(3, FechaCostaRica.Hoy, null, "falso.pdf", new byte[] { 1, 2, 3, 4, 5, 6 }, 6, true));

        Assert.Contains("solo se aceptan documentos PDF", ex.Message);
    }

    [Fact]
    public async Task Activar_con_fecha_de_inicio_pasada_pide_confirmar_la_fecha_real()
    {
        PrepararContrato(Borrador(FechaCostaRica.Hoy.AddDays(-20)));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.ActivarContratoAsync(3, FechaCostaRica.Hoy, null, "firmado.pdf", Pdf, 6, true));

        Assert.Contains("fecha real de vigencia", ex.Message);
    }

    [Fact]
    public async Task Activar_un_contrato_que_no_es_borrador_se_rechaza()
    {
        PrepararContrato(Contrato("Activo", FechaCostaRica.Hoy.AddDays(200)));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.ActivarContratoAsync(3, FechaCostaRica.Hoy, null, "firmado.pdf", Pdf, 6, true));

        Assert.Contains("solo se activan contratos en borrador", ex.Message);
    }

    [Fact]
    public async Task Activar_valido_guarda_el_documento_y_deja_auditoria()
    {
        PrepararContrato(Borrador());

        await _flujo.ActivarContratoAsync(3, FechaCostaRica.Hoy, null, "firmado.pdf", Pdf, 6, true);

        await _alquilerDA.Received(1).ActivarContratoAsync(3, FechaCostaRica.Hoy, null, "firmado.pdf", Pdf, 6);
        await _auditoriaDA.Received().RegistrarAsync(6, "Alquiler", "Contrato", 3, "CONTRATO_ACTIVADO", Arg.Any<string?>());
    }

    // ---------- GCFS-010: cancelar con penalización ----------
    [Fact]
    public async Task Cancelar_con_condicion_de_penalizacion_sin_monto_ni_justificacion_se_rechaza()
    {
        var contrato = Contrato("Activo", FechaCostaRica.Hoy.AddDays(200));
        contrato.Penalizacion = "Un mes de renta";
        PrepararContrato(contrato);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.CancelarContratoAsync(3, new CancelarContratoDto { Motivo = "Cierre" }, 1, true));

        Assert.Contains("penalización", ex.Message);
        await _alquilerDA.DidNotReceiveWithAnyArgs().CancelarContratoAsync(default, default!, default);
    }

    [Fact]
    public async Task Cancelar_con_fecha_posterior_al_vencimiento_se_rechaza()
    {
        var contrato = Contrato("Activo", FechaCostaRica.Hoy.AddDays(30));
        PrepararContrato(contrato);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.CancelarContratoAsync(3, new CancelarContratoDto { Motivo = "Cierre", FechaCancelacion = FechaCostaRica.Hoy.AddDays(60) }, 1, true));

        Assert.Contains("posterior al vencimiento", ex.Message);
    }

    [Fact]
    public async Task Cancelar_un_contrato_renovado_se_rechaza_y_muestra_su_estado()
    {
        var contrato = Contrato("Renovado");
        contrato.EstadoRegistrado = "Renovado";
        PrepararContrato(contrato);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.CancelarContratoAsync(3, new CancelarContratoDto { Motivo = "x" }, 1, true));

        Assert.Contains("renovado", ex.Message);
    }

    // ---------- CARR-003: renovar ----------
    private void PrepararContrato(ContratoDto contrato)
    {
        _alquilerDA.ObtenerContratoAsync(contrato.IdContrato).Returns(contrato);
        _alquilerDA.ListarEquiposDeContratoAsync(contrato.IdContrato)
            .Returns(new List<ContratoEquipoDto> { new() { IdEquipo = 1, NumeroSerie = "SN-1" } });
        _alquilerDA.ListarAccesoriosDeContratoAsync(contrato.IdContrato).Returns(new List<ContratoAccesorioDto>());
    }

    [Fact]
    public async Task Renovar_un_contrato_que_aun_no_esta_en_periodo_de_renovacion_se_rechaza()
    {
        PrepararContrato(Contrato("Activo", FechaCostaRica.Hoy.AddDays(200)));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.RenovarContratoAsync(3, new RenovarContratoDto { NuevaFechaVencimiento = FechaCostaRica.Hoy.AddYears(2) }, 1, true));

        Assert.Equal("El contrato aún no se encuentra en periodo de renovación.", ex.Message);
    }

    [Fact]
    public async Task Renovar_un_contrato_cancelado_se_rechaza()
    {
        PrepararContrato(Contrato("Cancelado"));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.RenovarContratoAsync(3, new RenovarContratoDto { NuevaFechaVencimiento = FechaCostaRica.Hoy.AddYears(2) }, 1, true));

        Assert.Equal("No es posible renovar un contrato cancelado.", ex.Message);
    }

    [Fact]
    public async Task Renovar_con_fecha_que_no_supera_el_vencimiento_se_rechaza()
    {
        var contrato = Contrato("Por vencer (30 días)", FechaCostaRica.Hoy.AddDays(10));
        PrepararContrato(contrato);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.RenovarContratoAsync(3, new RenovarContratoDto { NuevaFechaVencimiento = contrato.FechaVencimiento }, 1, true));

        Assert.Contains("posterior a la fecha de inicio de la renovación", ex.Message);
    }

    [Fact]
    public async Task Renovar_un_vendedor_no_puede_renovar_contratos_ajenos()
    {
        PrepararContrato(Contrato("Por vencer (30 días)", vendedor: 99));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.RenovarContratoAsync(3, new RenovarContratoDto { NuevaFechaVencimiento = FechaCostaRica.Hoy.AddYears(1) }, 6, false));

        Assert.Contains("que usted registró", ex.Message);
    }

    [Fact]
    public async Task Renovar_valido_registra_la_renovacion_y_la_auditoria()
    {
        PrepararContrato(Contrato("Por vencer (30 días)", FechaCostaRica.Hoy.AddDays(10)));

        _alquilerDA.InsertarContratoAsync(default!, default!, default!, default).ReturnsForAnyArgs(3);

        await _flujo.RenovarContratoAsync(3, new RenovarContratoDto { NuevaFechaVencimiento = FechaCostaRica.Hoy.AddYears(1) }, 1, true);

        // La renovación crea un borrador vinculado al contrato actual; no cambia el contrato hasta activarlo con el PDF firmado.
        await _alquilerDA.Received(1).InsertarContratoAsync(Arg.Is<SIGRA.Abstracciones.Modelos.DatosContratoModel>(d => d.IdContratoOrigen == 3),
            Arg.Any<IEnumerable<int>>(), Arg.Any<IEnumerable<AccesorioContratoItemDto>>(), 1);
        await _auditoriaDA.Received().RegistrarAsync(1, "Alquiler", "Contrato", 3, "RENOVACION_REGISTRADA", Arg.Any<string?>());
    }

    [Fact]
    public async Task Renovar_sin_dejar_equipos_en_el_contrato_se_rechaza()
    {
        PrepararContrato(Contrato("Vencido"));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.RenovarContratoAsync(3, new RenovarContratoDto
            {
                NuevaFechaVencimiento = FechaCostaRica.Hoy.AddYears(1),
                IdsRetirar = new List<int> { 1 }
            }, 1, true));

        Assert.Contains("al menos un equipo", ex.Message);
    }

    // ---------- CARR-004: cancelar ----------
    [Fact]
    public async Task Cancelar_sin_motivo_se_rechaza()
    {
        PrepararContrato(Contrato("Activo", FechaCostaRica.Hoy.AddDays(200)));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.CancelarContratoAsync(3, new CancelarContratoDto(), 1, true));

        Assert.Equal("Debe indicar el motivo de la cancelación.", ex.Message);
    }

    [Theory]
    [InlineData("Vencido")]
    [InlineData("Cancelado")]
    public async Task Cancelar_un_contrato_que_ya_no_esta_activo_se_rechaza(string estado)
    {
        PrepararContrato(Contrato(estado));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.CancelarContratoAsync(3, new CancelarContratoDto { Motivo = "x" }, 1, true));

        Assert.Equal($"El contrato no puede cancelarse porque su estado actual es {estado.ToLowerInvariant()}.", ex.Message);
    }

    [Fact]
    public async Task Cancelar_valido_libera_equipos_y_deja_auditoria()
    {
        PrepararContrato(Contrato("Activo", FechaCostaRica.Hoy.AddDays(200)));

        await _flujo.CancelarContratoAsync(3, new CancelarContratoDto { Motivo = "El cliente no continúa" }, 1, true);

        await _alquilerDA.Received(1).CancelarContratoAsync(3, Arg.Is<CancelarContratoDto>(d => d.Motivo == "El cliente no continúa"), 1);
        await _auditoriaDA.Received().RegistrarAsync(1, "Alquiler", "Contrato", 3, "CONTRATO_CANCELADO", Arg.Any<string?>());
    }

    // ---------- CARR-001: contacto inicial ----------
    private static RegistrarContactoDto ContactoValido() => new()
    {
        Empresa = "Marina Pez Vela",
        MedioContacto = "Correo",
        DatoContacto = "daniela@pezvela.example",
        Motivo = "Alquiler de 6 radios"
    };

    private void PrepararInsertContacto(int idContacto = 10)
    {
        _alquilerDA.InsertarContactoAsync(default!, default, default!, default!, default, default, default, default)
            .ReturnsForAnyArgs(idContacto);
        _alquilerDA.ListarContactosAsync(null).Returns(new List<ContactoDto>
        {
            new() { IdContacto = idContacto, Empresa = "Marina Pez Vela", Vendedor = "Kimberly Sanchez", IdVendedor = 6 }
        });
        _alquilerDA.ObtenerHistorialContactoAsync(idContacto).Returns(new List<ContactoHistorialDto>());
    }

    [Fact]
    public async Task Contacto_sin_empresa_o_medio_se_rechaza()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.RegistrarContactoAsync(new RegistrarContactoDto { MedioContacto = "Correo" }, 1));

        Assert.Equal("Debe ingresar al menos el nombre de la empresa y un medio de contacto.", ex.Message);
    }

    [Fact]
    public async Task Contacto_se_asigna_al_vendedor_que_indica_la_cascada()
    {
        PrepararInsertContacto();
        _alquilerDA.ObtenerSiguienteVendedorCascadaAsync().Returns(new VendedorDto { IdUsuario = 6, Nombre = "Kimberly Sanchez" });

        var resultado = await _flujo.RegistrarContactoAsync(ContactoValido(), 1);

        Assert.False(resultado.RequiereConfirmacion);
        await _alquilerDA.Received(1).InsertarContactoAsync("Marina Pez Vela", null, "Correo", "daniela@pezvela.example",
            "Alquiler de 6 radios", 6, "Asignación en cascada", 1);
    }

    [Fact]
    public async Task Contacto_sin_vendedores_disponibles_queda_en_espera()
    {
        PrepararInsertContacto();
        _alquilerDA.ObtenerSiguienteVendedorCascadaAsync().Returns((VendedorDto?)null);

        await _flujo.RegistrarContactoAsync(ContactoValido(), 1);

        await _alquilerDA.Received(1).InsertarContactoAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string>(),
            Arg.Any<string>(), Arg.Any<string?>(), null, Arg.Any<string?>(), 1);
        await _auditoriaDA.Received().RegistrarAsync(1, "Alquiler", "ContactoInicial", 10, "CONTACTO_SIN_VENDEDOR", Arg.Any<string?>());
    }

    // ---------- T-02: aviso al administrador por contacto sin vendedor ----------
    private void PrepararContactoEnEspera(int idContacto = 10)
    {
        _alquilerDA.InsertarContactoAsync(default!, default, default!, default!, default, default, default, default)
            .ReturnsForAnyArgs(idContacto);
        _alquilerDA.ListarContactosAsync(null).Returns(new List<ContactoDto>
        {
            new()
            {
                IdContacto = idContacto, Empresa = "Marina Pez Vela", Contacto = "Daniela Ruiz", MedioContacto = "Correo",
                DatoContacto = "daniela@pezvela.example", Motivo = "Alquiler de 6 radios", Estado = "En espera", RegistradoPor = "Recepción"
            }
        });
        _alquilerDA.ObtenerHistorialContactoAsync(idContacto).Returns(new List<ContactoHistorialDto>());
        _alquilerDA.ObtenerSiguienteVendedorCascadaAsync().Returns((VendedorDto?)null);
    }

    [Fact]
    public async Task Contacto_sin_vendedor_avisa_a_cada_administrador_activo_una_sola_vez()
    {
        PrepararContactoEnEspera();
        _alquilerDA.ListarAdministradoresAsync().Returns(new List<AdministradorDto>
        {
            new() { IdUsuario = 1, Nombre = "Admin", Correo = "admin@radifaxcr.com" },
            new() { IdUsuario = 20, Nombre = "Otro admin", Correo = "otro@radifaxcr.com" }
        });

        var resultado = await _flujo.RegistrarContactoAsync(ContactoValido(), 11);

        Assert.NotNull(resultado.Contacto);
        foreach (var admin in new[] { 1, 20 })
            await _notificaciones.Received(1).RegistrarAsync(admin, 3, "Contacto sin vendedor: Marina Pez Vela",
                Arg.Is<string>(m => m.Contains("Marina Pez Vela") && m.Contains("Daniela Ruiz") && m.Contains("Correo")
                    && m.Contains("daniela@pezvela.example") && m.Contains("Alquiler de 6 radios") && m.Contains("Recepción")
                    && m.Contains("Alquiler > Contactos iniciales")),
                "ContactoInicial", 10, "ContactoSinVendedor", "CSV-10", true);
        await _notificaciones.ReceivedWithAnyArgs(2).RegistrarAsync(default, default, default!, default!, default, default, default!, default, default);
    }

    [Fact]
    public async Task Contacto_sin_vendedor_y_sin_administradores_se_registra_sin_avisos()
    {
        PrepararContactoEnEspera();
        _alquilerDA.ListarAdministradoresAsync().Returns(new List<AdministradorDto>());

        var resultado = await _flujo.RegistrarContactoAsync(ContactoValido(), 11);

        Assert.Equal(10, resultado.Contacto!.IdContacto);
        await _notificaciones.DidNotReceiveWithAnyArgs().RegistrarAsync(default, default, default!, default!, default, default, default!, default, default);
    }

    [Fact]
    public async Task Fallo_al_avisar_no_revierte_ni_bloquea_el_registro_del_contacto()
    {
        PrepararContactoEnEspera();
        _alquilerDA.ListarAdministradoresAsync().Returns(new List<AdministradorDto>
        {
            new() { IdUsuario = 1, Nombre = "Admin" },
            new() { IdUsuario = 20, Nombre = "Otro admin" }
        });
        _notificaciones.RegistrarAsync(1, default, default!, default!, default, default, default!, default, default)
            .ReturnsForAnyArgs(Task.FromException<long>(new InvalidOperationException("BD caída")));

        var resultado = await _flujo.RegistrarContactoAsync(ContactoValido(), 11);

        Assert.Equal(10, resultado.Contacto!.IdContacto);
        Assert.Contains("sin vendedor", resultado.Mensaje);
        await _notificaciones.ReceivedWithAnyArgs(2).RegistrarAsync(default, default, default!, default!, default, default, default!, default, default);
    }

    [Fact]
    public async Task Fallo_al_listar_administradores_no_bloquea_el_registro_del_contacto()
    {
        PrepararContactoEnEspera();
        _alquilerDA.ListarAdministradoresAsync().Returns(Task.FromException<List<AdministradorDto>>(new InvalidOperationException("BD caída")));

        var resultado = await _flujo.RegistrarContactoAsync(ContactoValido(), 11);

        Assert.Equal(10, resultado.Contacto!.IdContacto);
    }

    [Fact]
    public async Task Contacto_con_vendedor_no_avisa_a_los_administradores()
    {
        PrepararInsertContacto();
        _alquilerDA.ObtenerSiguienteVendedorCascadaAsync().Returns(new VendedorDto { IdUsuario = 6, Nombre = "Kimberly Sanchez" });

        await _flujo.RegistrarContactoAsync(ContactoValido(), 1);

        await _alquilerDA.DidNotReceive().ListarAdministradoresAsync();
        await _notificaciones.DidNotReceiveWithAnyArgs().RegistrarAsync(default, default, default!, default!, default, default, default!, default, default);
    }

    [Fact]
    public async Task Contacto_repetido_en_24_horas_pide_confirmacion_y_no_se_guarda()
    {
        _alquilerDA.ObtenerContactoRecienteAsync("Marina Pez Vela")
            .Returns(new ContactoRecienteDto { IdContacto = 4, Empresa = "Marina Pez Vela", FechaRegistro = FechaCostaRica.Ahora.AddHours(-3) });

        var resultado = await _flujo.RegistrarContactoAsync(ContactoValido(), 1);

        Assert.True(resultado.RequiereConfirmacion);
        await _alquilerDA.DidNotReceiveWithAnyArgs().InsertarContactoAsync(default!, default, default!, default!, default, default, default, default);
    }

    [Fact]
    public async Task Reasignar_contacto_exige_motivo()
    {
        _alquilerDA.ExisteContactoAsync(10).Returns(true);

        await Assert.ThrowsAsync<ValidacionException>(() =>
            _flujo.ReasignarContactoAsync(10, new ReasignarContactoDto { IdVendedor = 6 }, 1));
    }

    // ---------- CARR-007: baterías ----------
    [Fact]
    public async Task Cambio_de_bateria_sin_serie_se_rechaza()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.RegistrarCambioBateriaAsync(new RegistrarBateriaDto { IdEquipo = 7 }, 1));

        Assert.Equal("Debe indicar el número de serie de la batería nueva.", ex.Message);
    }

    [Fact]
    public async Task Cambio_de_bateria_con_fecha_futura_se_rechaza()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _flujo.RegistrarCambioBateriaAsync(new RegistrarBateriaDto
            {
                IdEquipo = 7,
                NumeroSerieBateria = "KNB45-1",
                FechaCambio = FechaCostaRica.Hoy.AddDays(2)
            }, 1));

        Assert.Equal("La fecha del cambio no puede ser futura.", ex.Message);
    }

    // ---------- CARR-005: vencimientos y alertas ----------
    [Fact]
    public async Task Alerta_se_registra_cuando_el_correo_sale()
    {
        _alquilerDA.MarcarContratosVencidosAsync().Returns(0);
        _alquilerDA.ListarAlertasPendientesAsync().Returns(new List<AlertaContratoDto>
        {
            new() { IdContrato = 3, Empresa = "Hotel", CorreoCliente = "c@hotel.example", Tipo = "30 dias", FechaVencimiento = FechaCostaRica.Hoy.AddDays(20) }
        });
        _alquilerDA.ListarAdministradoresAsync().Returns(new List<AdministradorDto>());

        var resultado = await _flujo.ProcesarVencimientosAsync();

        Assert.Equal(1, resultado.AlertasGeneradas);
        await _alquilerDA.Received(1).RegistrarAlertaAsync(3, "30 dias");
    }

    // ---------- T-02: alertas de contratos en la campana ----------
    [Fact]
    public async Task Alerta_de_contrato_avisa_en_la_campana_al_vendedor_y_a_los_administradores_sin_correo_extra()
    {
        _alquilerDA.MarcarContratosVencidosAsync().Returns(0);
        _alquilerDA.ListarAlertasPendientesAsync().Returns(new List<AlertaContratoDto>
        {
            new() { IdContrato = 3, Empresa = "Hotel", CorreoCliente = "c@hotel.example", Tipo = "90 dias", FechaVencimiento = FechaCostaRica.Hoy.AddDays(80), IdVendedor = 6 }
        });
        _alquilerDA.ListarAdministradoresAsync().Returns(new List<AdministradorDto> { new() { IdUsuario = 1, Nombre = "Admin", Correo = "a@x.cr" } });

        await _flujo.ProcesarVencimientosAsync();

        await _notificaciones.Received(1).RegistrarAsync(6, 3, Arg.Any<string>(), Arg.Is<string>(m => m.Contains("Hotel")), "Contrato", 3, "Contrato", "CTA-3-90dias-6", false);
        await _notificaciones.Received(1).RegistrarAsync(1, 3, Arg.Any<string>(), Arg.Any<string>(), "Contrato", 3, "Contrato", "CTA-3-90dias-1", false);
    }

    [Fact]
    public async Task Alerta_de_contrato_cuyo_vendedor_es_administrador_no_se_duplica_y_sin_vendedor_solo_avisa_a_administradores()
    {
        _alquilerDA.ListarAlertasPendientesAsync().Returns(new List<AlertaContratoDto>
        {
            new() { IdContrato = 3, Empresa = "Hotel", Tipo = "30 dias", FechaVencimiento = FechaCostaRica.Hoy.AddDays(10), IdVendedor = 1 },
            new() { IdContrato = 4, Empresa = "Marina", Tipo = "3 anios", FechaVencimiento = FechaCostaRica.Hoy.AddDays(200), IdVendedor = null }
        });
        _alquilerDA.ListarAdministradoresAsync().Returns(new List<AdministradorDto> { new() { IdUsuario = 1, Nombre = "Admin", Correo = "a@x.cr" } });

        await _flujo.ProcesarVencimientosAsync();

        await _notificaciones.Received(1).RegistrarAsync(1, 3, Arg.Any<string>(), Arg.Any<string>(), "Contrato", 3, "Contrato", "CTA-3-30dias-1", false);
        await _notificaciones.Received(1).RegistrarAsync(1, 3, Arg.Any<string>(), Arg.Any<string>(), "Contrato", 4, "Contrato", "CTA-4-3anios-1", false);
        await _notificaciones.ReceivedWithAnyArgs(2).RegistrarAsync(default, default, default!, default!, default, default, default!, default, default);
    }

    [Fact]
    public async Task Fallo_del_aviso_de_contrato_no_rompe_el_proceso_de_vencimientos()
    {
        _alquilerDA.ListarAlertasPendientesAsync().Returns(new List<AlertaContratoDto>
        {
            new() { IdContrato = 3, Empresa = "Hotel", CorreoCliente = "c@hotel.example", Tipo = "30 dias", FechaVencimiento = FechaCostaRica.Hoy.AddDays(10), IdVendedor = 6 }
        });
        _alquilerDA.ListarAdministradoresAsync().Returns(new List<AdministradorDto>());
        _notificaciones.RegistrarAsync(default, default, default!, default!, default, default, default!, default, default)
            .ReturnsForAnyArgs(Task.FromException<long>(new InvalidOperationException("BD caída")));

        var resultado = await _flujo.ProcesarVencimientosAsync();

        Assert.Equal(1, resultado.AlertasGeneradas);
        await _alquilerDA.Received(1).RegistrarAlertaAsync(3, "30 dias");
    }

    [Fact]
    public async Task Alerta_no_se_registra_si_ningun_correo_pudo_enviarse()
    {
        _alquilerDA.ListarAlertasPendientesAsync().Returns(new List<AlertaContratoDto>
        {
            new() { IdContrato = 3, Empresa = "Hotel", CorreoCliente = "c@hotel.example", Tipo = "90 dias", FechaVencimiento = FechaCostaRica.Hoy.AddDays(80) }
        });
        _alquilerDA.ListarAdministradoresAsync().Returns(new List<AdministradorDto>());
        _email.EnviarAsync(default!, default!, default!, default!).ReturnsForAnyArgs(Task.FromException(new InvalidOperationException("sin clave")));

        var resultado = await _flujo.ProcesarVencimientosAsync();

        Assert.Equal(0, resultado.AlertasGeneradas);
        Assert.Single(resultado.Errores);
        await _alquilerDA.DidNotReceiveWithAnyArgs().RegistrarAlertaAsync(default, default!);
    }
}
