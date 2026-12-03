using NSubstitute;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Flujo.Flujos;

namespace SIGRA.Pruebas;

// Giras y planificación de rutas (GCFS) y panel de giras del dashboard (DAR-023 a 027): reglas que valida el flujo antes de tocar la base.
public class GirasFlujoPruebas
{
    private readonly IGirasDA _da = Substitute.For<IGirasDA>();
    private readonly IDashboardDA _dash = Substitute.For<IDashboardDA>();
    private GirasFlujo Flujo() => new(_da);

    private static CrearGiraDto GiraValida() => new()
    {
        Nombre = "  Mantenimiento zona norte ", Tipo = "Programada", FechaInicio = new DateTime(2026, 12, 10, 8, 0, 0),
        Objetivo = " Revisión de radios ", Tecnicos = [4, 7],
    };

    // ---------- Crear ----------
    [Fact]
    public async Task Crear_gira_valida_limpia_los_espacios_y_la_guarda()
    {
        _da.CrearAsync(default!, default).ReturnsForAnyArgs(15);

        var id = await Flujo().CrearAsync(GiraValida(), 2);

        Assert.Equal(15, id);
        await _da.Received(1).CrearAsync(Arg.Is<CrearGiraDto>(g => g.Nombre == "Mantenimiento zona norte" && g.Objetivo == "Revisión de radios"), 2);
    }

    [Fact]
    public async Task Instalacion_sin_sitio_o_con_cobertura_desfavorable_no_llega_a_la_base()
    {
        var gira = GiraValida();
        gira.Tipo = "Instalacion";
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(gira, 2));
        gira.SitioInstalacion = new()
        {
            Nombre = "Cerro B", Latitud = 9.5m, Longitud = -84m, PropiedadRadifax = true,
            ResultadoCobertura = "Desfavorable",
        };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(gira, 2));
        await _da.DidNotReceiveWithAnyArgs().CrearAsync(default!, default);
    }

    [Fact]
    public async Task Instalacion_en_terreno_de_radifax_descarta_permiso_y_normaliza_el_punto()
    {
        var gira = GiraValida();
        gira.Tipo = "Instalacion";
        gira.SitioInstalacion = new()
        {
            Nombre = "  Cerro B ", Latitud = 9.1234565m, Longitud = -84.1234565m,
            PropiedadRadifax = true, ReferenciaPermiso = " No aplica ",
        };

        await Flujo().CrearAsync(gira, 2);
        await Flujo().HistorialInstalacionesAsync(9.1234565m, -84.1234565m);

        await _da.Received(1).CrearAsync(Arg.Is<CrearGiraDto>(dto => dto.SitioInstalacion!.Nombre == "Cerro B" &&
            dto.SitioInstalacion.Latitud == 9.123457m && dto.SitioInstalacion.Longitud == -84.123457m &&
            dto.SitioInstalacion.ReferenciaPermiso == null), 2);
        await _da.Received(1).HistorialInstalacionesAsync(9.123457m, -84.123457m);
    }

    [Theory]
    [InlineData("", "Ingrese un nombre")]
    [InlineData("   ", "Ingrese un nombre")]
    public async Task Crear_sin_nombre_pide_el_nombre(string nombre, string esperado)
    {
        var g = GiraValida(); g.Nombre = nombre;
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(g, 2));
        Assert.Contains(esperado, ex.Message);
        await _da.DidNotReceiveWithAnyArgs().CrearAsync(default!, default);
    }

    [Fact]
    public async Task Crear_con_nombre_de_mas_de_150_caracteres_se_rechaza()
    {
        var g = GiraValida(); g.Nombre = new string('a', 151);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(g, 2));
    }

    [Fact]
    public async Task Crear_sin_objetivo_pide_el_objetivo()
    {
        var g = GiraValida(); g.Objetivo = " ";
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(g, 2));
        Assert.Contains("objetivo", ex.Message);
    }

    [Fact]
    public async Task Crear_con_tipo_desconocido_o_express_se_rechaza_porque_esa_gira_tiene_su_propio_flujo()
    {
        foreach (var tipo in new[] { "Otra", "Express", "" })
        {
            var g = GiraValida(); g.Tipo = tipo;
            var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(g, 2));
            Assert.Contains("tipo de gira", ex.Message);
        }
    }

    [Fact]
    public async Task Crear_sin_fecha_o_con_fecha_imposible_se_rechaza()
    {
        var sinFecha = GiraValida(); sinFecha.FechaInicio = null;
        var antigua = GiraValida(); antigua.FechaInicio = new DateTime(1700, 1, 1);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(sinFecha, 2));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(antigua, 2));
    }

    [Fact]
    public async Task Crear_exige_al_menos_un_tecnico_sin_repetidos_ni_ids_invalidos()
    {
        var ninguno = GiraValida(); ninguno.Tecnicos = [];
        var repetido = GiraValida(); repetido.Tecnicos = [4, 4];
        var invalido = GiraValida(); invalido.Tecnicos = [4, 0];
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(ninguno, 2));
        Assert.Contains("al menos un técnico", ex.Message);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(repetido, 2));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearAsync(invalido, 2));
        await _da.DidNotReceiveWithAnyArgs().CrearAsync(default!, default);
    }

    // ---------- Vehículos y configuración ----------
    [Fact]
    public async Task La_placa_del_vehiculo_se_guarda_en_mayusculas_y_sin_espacios()
    {
        await Flujo().CrearVehiculoAsync(new CrearVehiculoGiraDto { Placa = " sjb-4521 ", Descripcion = "  " }, 2);
        await _da.Received(1).CrearVehiculoAsync(Arg.Is<CrearVehiculoGiraDto>(v => v.Placa == "SJB-4521" && v.Descripcion == null), 2);
    }

    [Fact]
    public async Task Vehiculo_sin_placa_o_con_placa_larga_se_rechaza()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearVehiculoAsync(new CrearVehiculoGiraDto { Placa = " " }, 2));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearVehiculoAsync(new CrearVehiculoGiraDto { Placa = new string('A', 21) }, 2));
        await _da.DidNotReceiveWithAnyArgs().CrearVehiculoAsync(default!, default);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    public async Task La_jornada_debe_estar_entre_1_y_1440_minutos(int minutos)
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().GuardarConfiguracionAsync(minutos, 2));
        await _da.DidNotReceiveWithAnyArgs().GuardarConfiguracionAsync(default, default);
    }

    [Fact]
    public async Task Una_jornada_valida_se_guarda()
    {
        await Flujo().GuardarConfiguracionAsync(480, 2);
        await _da.Received(1).GuardarConfiguracionAsync(480, 2);
    }

    // ---------- Paradas ----------
    [Fact]
    public async Task Agregar_cliente_exige_cliente_tecnico_y_duracion_valida()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().AgregarClienteAsync(1, new AgregarClienteGiraDto { IdCliente = 0, IdTecnico = 4 }, 2));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().AgregarClienteAsync(1, new AgregarClienteGiraDto { IdCliente = 3, IdTecnico = 0 }, 2));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().AgregarClienteAsync(1, new AgregarClienteGiraDto { IdCliente = 3, IdTecnico = 4, MinutosEstimados = -5 }, 2));
        await _da.DidNotReceiveWithAnyArgs().AgregarClienteAsync(default, default!, default);
    }

    [Fact]
    public async Task Ordenar_paradas_sin_clientes_pide_agregar_uno_antes()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().OrdenarParadasAsync(1, [], 2));
        Assert.Contains("al menos un cliente", ex.Message);
    }

    [Fact]
    public async Task Ordenar_paradas_con_ids_repetidos_o_invalidos_se_rechaza()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().OrdenarParadasAsync(1, [5, 5], 2));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().OrdenarParadasAsync(1, [5, -1], 2));
        await Flujo().OrdenarParadasAsync(1, [6, 5], 2);
        await _da.Received(1).OrdenarParadasAsync(1, Arg.Is<List<int>>(l => l.SequenceEqual(new[] { 6, 5 })), 2);
    }

    [Theory]
    [InlineData(91, 10)]
    [InlineData(-91, 10)]
    [InlineData(10, 181)]
    [InlineData(10, -181)]
    public async Task Las_coordenadas_fuera_de_rango_se_rechazan(double lat, double lon)
    {
        var dto = new CoordenadasGiraDto { Latitud = (decimal)lat, Longitud = (decimal)lon };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().GuardarCoordenadasAsync(1, 2, 3, dto));
    }

    [Fact]
    public async Task Las_coordenadas_de_Costa_Rica_se_guardan_y_las_vacias_se_rechazan()
    {
        await Flujo().GuardarCoordenadasAsync(1, 2, 3, new CoordenadasGiraDto { Latitud = 9.93m, Longitud = -84.08m });
        await _da.Received(1).GuardarCoordenadasAsync(1, 2, 3, Arg.Any<CoordenadasGiraDto>());
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().GuardarCoordenadasAsync(1, 2, 3, new CoordenadasGiraDto()));
    }

    // ---------- Operaciones del técnico, cierre y cancelación ----------
    [Theory]
    [InlineData("Iniciar")]
    [InlineData("Llegada")]
    [InlineData("Regreso")]
    [InlineData("Checklist")]
    public async Task Las_operaciones_conocidas_del_tecnico_llegan_a_la_base(string operacion)
    {
        await Flujo().OperacionTecnicoAsync(1, 4, new OperacionTecnicoGiraDto { Operacion = operacion });
        await _da.Received(1).OperacionTecnicoAsync(1, 4, Arg.Is<OperacionTecnicoGiraDto>(o => o.Operacion == operacion));
    }

    [Fact]
    public async Task Una_operacion_desconocida_se_rechaza()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().OperacionTecnicoAsync(1, 4, new OperacionTecnicoGiraDto { Operacion = "Borrar" }));
        Assert.Contains("operación", ex.Message);
        await _da.DidNotReceiveWithAnyArgs().OperacionTecnicoAsync(default, default, default!);
    }

    [Fact]
    public async Task Cerrar_con_observaciones_de_mas_de_2000_caracteres_se_rechaza()
    {
        var dto = new CerrarGiraDto { Observaciones = new string('x', 2001) };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CerrarAsync(1, 2, dto));
        await _da.DidNotReceiveWithAnyArgs().CerrarAsync(default, default, default!);
    }

    [Fact]
    public async Task Cerrar_con_una_excepcion_de_regreso_demasiado_larga_se_rechaza()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CerrarAsync(1, 2, new CerrarGiraDto { ExcepcionRegreso = new string('x', 501) }));
    }

    [Fact]
    public async Task Cerrar_con_una_venta_incompleta_se_rechaza()
    {
        var dto = new CerrarGiraDto { Ventas = [new VentaGiraEntradaDto { IdCliente = 1, IdEquipo = 2, Cantidad = 0, Monto = 100 }] };
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CerrarAsync(1, 2, dto));
        Assert.Contains("venta", ex.Message);
    }

    [Fact]
    public async Task Las_horas_manuales_del_cierre_se_convierten_de_hora_de_Costa_Rica_a_UTC()
    {
        var dto = new CerrarGiraDto { SalidaManual = new DateTime(2026, 12, 2, 8, 0, 0), RegresoManual = new DateTime(2026, 12, 2, 15, 30, 0) };
        await Flujo().CerrarAsync(1, 2, dto);
        await _da.Received(1).CerrarAsync(1, 2, Arg.Is<CerrarGiraDto>(d => d.SalidaManual == new DateTime(2026, 12, 2, 14, 0, 0) && d.RegresoManual == new DateTime(2026, 12, 2, 21, 30, 0)));
    }

    [Fact]
    public async Task Cancelar_exige_un_motivo_de_hasta_500_caracteres()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CancelarAsync(1, 2, "   "));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CancelarAsync(1, 2, new string('x', 501)));
        await Flujo().CancelarAsync(1, 2, "  Lluvia fuerte ");
        await _da.Received(1).CancelarAsync(1, 2, "Lluvia fuerte");
    }

    // ---------- Gira express y auditoría ----------
    [Fact]
    public async Task La_gira_express_exige_cliente_tecnico_y_motivo()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearExpressAsync(new CrearGiraExpressDto { IdCliente = 1, IdTecnico = 4, Motivo = " " }, 2));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().CrearExpressAsync(new CrearGiraExpressDto { IdCliente = 0, IdTecnico = 4, Motivo = "Falla" }, 2));
        _da.CrearExpressAsync(default!, default).ReturnsForAnyArgs(9);
        Assert.Equal(9, await Flujo().CrearExpressAsync(new CrearGiraExpressDto { IdCliente = 1, IdTecnico = 4, Motivo = " Falla del enlace " }, 2));
    }

    [Fact]
    public async Task Formalizar_una_express_exige_nombre_objetivo_y_tecnicos_validos()
    {
        var dto = new FormalizarGiraExpressDto { Nombre = "Atención", Objetivo = "Reparar", Tecnicos = [4, 4] };
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().FormalizarExpressAsync(1, dto, 2));
        dto.Tecnicos = [4];
        await Flujo().FormalizarExpressAsync(1, dto, 2);
        await _da.Received(1).FormalizarExpressAsync(1, dto, 2);
    }

    [Fact]
    public async Task La_auditoria_con_rango_invertido_avisa_y_no_consulta()
    {
        var filtro = new FiltroAuditoriaGirasDto { Desde = new DateTime(2026, 12, 10), Hasta = new DateTime(2026, 12, 1) };
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().AuditoriaAsync(filtro));
        Assert.Contains("fecha inicial", ex.Message);
        await _da.DidNotReceiveWithAnyArgs().AuditoriaAsync(default!);
    }

    [Fact]
    public async Task Actualizar_equipos_exige_tecnico_y_equipo_validos()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().ActualizarEquiposAsync(1, 2, 3, new ActualizarEquiposGiraDto { IdTecnico = 0 }));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Flujo().ActualizarEquiposAsync(1, 2, 3, new ActualizarEquiposGiraDto { IdTecnico = 4, IdEquipoManual = 0 }));
    }

    // ---------- Panel de giras del dashboard (DAR-023 a 027) ----------
    [Fact]
    public async Task El_panel_de_giras_con_rango_invertido_no_consulta()
    {
        var flujo = new DashboardFlujo(_dash);
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => flujo.ObtenerGirasAsync(null, null, new DateTime(2026, 12, 10), new DateTime(2026, 12, 1)));
        Assert.Equal("El rango de fechas ingresado no es válido.", ex.Message);
        await _dash.DidNotReceiveWithAnyArgs().ObtenerGirasAsync(default, default, default, default);
    }

    [Fact]
    public async Task El_panel_de_giras_rechaza_un_tipo_de_gira_desconocido()
    {
        var flujo = new DashboardFlujo(_dash);
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => flujo.ObtenerGirasAsync(null, "Otra", null, null));
        Assert.Contains("tipo de gira", ex.Message);
    }

    [Fact]
    public async Task El_panel_de_giras_pasa_los_filtros_sin_hora_y_trata_el_tipo_vacio_como_todos()
    {
        _dash.ObtenerGirasAsync(default, default, default, default).ReturnsForAnyArgs(new DashboardGirasDto());
        var flujo = new DashboardFlujo(_dash);

        await flujo.ObtenerGirasAsync(4, "Express", new DateTime(2026, 7, 1, 15, 0, 0), new DateTime(2026, 12, 2, 9, 0, 0));
        await flujo.ObtenerGirasAsync(null, " ", null, null);

        await _dash.Received(1).ObtenerGirasAsync(4, "Express", new DateTime(2026, 7, 1), new DateTime(2026, 12, 2));
        await _dash.Received(1).ObtenerGirasAsync(null, null, null, null);
    }
}
