using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Modelos;
using SIGRA.Abstracciones.Servicios;
using SIGRA.DA.Servicios;
using SIGRA.Flujo.Flujos;
using SIGRA.Flujo.Servicios;

namespace SIGRA.Pruebas;

// AIA-001: catálogo cerrado de consultas de solo lectura, permisos y alcance por rol, y conexión con Claude (sin llamar a internet).
public class CatalogoConsultasAiaPruebas
{
    [Fact]
    public void Cada_consulta_tiene_nombre_valido_para_herramienta_procedimiento_de_lectura_y_esquema_json()
    {
        var codigos = CatalogoConsultasAia.Consultas.Select(c => c.Codigo).ToList();
        Assert.Equal(codigos.Count, codigos.Distinct().Count());
        foreach (var c in CatalogoConsultasAia.Consultas)
        {
            Assert.Matches("^[a-zA-Z0-9_-]{1,64}$", c.Codigo);
            Assert.Matches("^sp_AiaLectura_[A-Za-z]+$", c.Procedimiento);
            var esquema = JsonDocument.Parse(CatalogoConsultasAia.EsquemaJson(c)).RootElement;
            Assert.Equal("object", esquema.GetProperty("type").GetString());
            Assert.Equal(c.Parametros.Count, esquema.GetProperty("properties").EnumerateObject().Count());
        }
    }

    [Fact]
    public void Validar_convierte_los_argumentos_a_los_tipos_del_procedimiento()
    {
        var consulta = CatalogoConsultasAia.Buscar("buscar_boletas")!;

        var p = CatalogoConsultasAia.Validar(consulta, "{\"texto\":\"  Bomberos \",\"estado\":\"en proceso\",\"soloAbiertas\":true,\"desde\":\"2026-11-01\",\"maximo\":\"15\"}");

        Assert.Equal("Bomberos", p["Texto"]);
        Assert.Equal("En proceso", p["Estado"]);
        Assert.Equal(true, p["SoloAbiertas"]);
        Assert.Equal(new DateTime(2026, 11, 1), p["Desde"]);
        Assert.Equal(15L, p["Maximo"]);
        Assert.Empty(CatalogoConsultasAia.Validar(CatalogoConsultasAia.Buscar("resumen_inventario")!, null));
    }

    [Theory]
    [InlineData("buscar_boletas", "{\"sql\":\"DROP TABLE Ticket\"}")]
    [InlineData("buscar_boletas", "{\"maximo\":9999}")]
    [InlineData("buscar_boletas", "{\"estado\":\"Inventada\"}")]
    [InlineData("buscar_boletas", "{\"desde\":\"01/11/2026\"}")]
    [InlineData("buscar_boletas", "[1,2]")]
    [InlineData("buscar_boletas", "{no es json")]
    [InlineData("detalle_boleta", "{}")]
    [InlineData("detalle_boleta", "{\"numeroBoleta\":\"abc\"}")]
    public void Validar_rechaza_argumentos_desconocidos_fuera_de_rango_o_mal_formados(string codigo, string argumentos)
    {
        Assert.Throws<ValidacionException>(() => CatalogoConsultasAia.Validar(CatalogoConsultasAia.Buscar(codigo)!, argumentos));
    }

    [Fact]
    public void Las_opciones_aceptan_mayusculas_y_tildes_distintas_y_el_codigo_de_consulta_es_exacto()
    {
        var p = CatalogoConsultasAia.Validar(CatalogoConsultasAia.Buscar("tecnicos_disponibles")!, "{\"fecha\":\"2026-12-03\",\"especialidad\":\"radios\"}");

        Assert.Equal("Radios", p["Especialidad"]);
        Assert.Null(CatalogoConsultasAia.Buscar("Buscar_Boletas"));
        Assert.Null(CatalogoConsultasAia.Buscar("borrar_todo"));
    }
}

public class AiaConsultasFlujoPruebas
{
    private const int Admin = 1, Tecnico = 4, Vendedor = 7, Cliente = 9;
    private readonly IAiaConsultaDA _da = Substitute.For<IAiaConsultaDA>();
    private readonly IAiaDA _aia = Substitute.For<IAiaDA>();
    private readonly IUsuarioDA _usuarios = Substitute.For<IUsuarioDA>();
    private readonly IRolPermisoDA _permisos = Substitute.For<IRolPermisoDA>();
    private readonly AiaConsultasFlujo _flujo;
    private IReadOnlyDictionary<string, object?>? _parametros;

    public AiaConsultasFlujoPruebas()
    {
        _usuarios.ObtenerPorIdAsync(Admin).Returns(new UsuarioModel { IdUsuario = Admin, IdRol = 1, NombreRol = "Administrador del sistema", Activo = true });
        _usuarios.ObtenerPorIdAsync(Tecnico).Returns(new UsuarioModel { IdUsuario = Tecnico, IdRol = 4, NombreRol = "Técnico", Activo = true });
        _usuarios.ObtenerPorIdAsync(Vendedor).Returns(new UsuarioModel { IdUsuario = Vendedor, IdRol = 5, NombreRol = "Vendedor / Ejecutivo de cuenta", Activo = true });
        _usuarios.ObtenerPorIdAsync(Cliente).Returns(new UsuarioModel { IdUsuario = Cliente, IdRol = 9, NombreRol = "Cliente", IdCliente = 3, Activo = true });
        _permisos.ObtenerPorRolAsync(1).Returns(new List<PermisoModuloDto> { new() { IdModulo = 2, Lectura = true }, new() { IdModulo = 8, Lectura = true }, new() { IdModulo = 10, Lectura = true } });
        _permisos.ObtenerPorRolAsync(4).Returns(new List<PermisoModuloDto> { new() { IdModulo = 2, Lectura = true }, new() { IdModulo = 8, Lectura = false } });
        _permisos.ObtenerPorRolAsync(5).Returns(new List<PermisoModuloDto> { new() { IdModulo = 10, Lectura = true } });
        _permisos.ObtenerPorRolAsync(9).Returns(new List<PermisoModuloDto> { new() { IdModulo = 2, Lectura = true } });
        _da.EjecutarAsync(Arg.Any<string>(), Arg.Do<IReadOnlyDictionary<string, object?>>(p => _parametros = p)).Returns(_ => new List<Dictionary<string, object?>>
        {
            new() { ["NumeroBoleta"] = 101L, ["Empresa"] = "Bomberos", ["TotalCoincidencias"] = 3 },
            new() { ["NumeroBoleta"] = 100L, ["Empresa"] = "ICE", ["TotalCoincidencias"] = 3 },
        });
        _flujo = new AiaConsultasFlujo(_da, _aia, _usuarios, _permisos);
    }

    [Fact]
    public async Task Una_consulta_permitida_devuelve_las_filas_marca_si_hay_mas_y_queda_en_el_historial()
    {
        var r = await _flujo.EjecutarAsync("buscar_boletas", "{\"soloAbiertas\":true}", Admin);

        await _da.Received().EjecutarAsync("sp_AiaLectura_Boletas", Arg.Any<IReadOnlyDictionary<string, object?>>());
        Assert.Equal(2, r.Filas.Count);
        Assert.Equal(3, r.TotalCoincidencias);
        Assert.True(r.Truncado);
        Assert.Equal("Exitoso", r.Estado);
        Assert.DoesNotContain("TotalCoincidencias", r.Filas[0].Keys);
        await _aia.Received().RegistrarAccionAsync("Modelo", "Consulta", Admin, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Exitoso", Arg.Any<string?>());
    }

    [Fact]
    public async Task El_tecnico_solo_ve_sus_boletas_y_el_vendedor_solo_sus_clientes_pero_el_administrador_ve_todo()
    {
        await _flujo.EjecutarAsync("buscar_boletas", "{}", Tecnico);
        Assert.Equal(Tecnico, _parametros!["IdTecnicoAlcance"]);

        await _flujo.EjecutarAsync("buscar_cliente", "{\"texto\":\"ice\"}", Vendedor);
        Assert.Equal(Vendedor, _parametros!["IdVendedorAlcance"]);

        await _flujo.EjecutarAsync("buscar_boletas", "{}", Admin);
        Assert.DoesNotContain("IdTecnicoAlcance", _parametros!.Keys);
        await _flujo.EjecutarAsync("buscar_cliente", "{\"texto\":\"ice\"}", Admin);
        Assert.DoesNotContain("IdVendedorAlcance", _parametros!.Keys);
    }

    [Fact]
    public async Task Sin_permiso_de_lectura_o_siendo_cliente_se_deniega_y_se_registra_sin_tocar_la_base()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.EjecutarAsync("giras_del_dia", "{\"fecha\":\"2026-12-03\"}", Tecnico));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.EjecutarAsync("buscar_boletas", "{}", Cliente));
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.EjecutarAsync("buscar_boletas", "{}", 999));

        await _aia.Received().RegistrarAccionAsync("Modelo", "AccesoDenegado", Tecnico, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Denegado", Arg.Any<string?>());
        await _da.DidNotReceiveWithAnyArgs().EjecutarAsync(default!, default!);
    }

    [Fact]
    public async Task Una_consulta_fuera_del_catalogo_o_con_argumentos_invalidos_nunca_llega_a_la_base()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _flujo.EjecutarAsync("borrar_todo", "{}", Admin));
        await Assert.ThrowsAsync<ValidacionException>(() => _flujo.EjecutarAsync("detalle_boleta", "{\"numeroBoleta\":\"abc\"}", Admin));

        await _da.DidNotReceiveWithAnyArgs().EjecutarAsync(default!, default!);
        await _aia.Received().RegistrarAccionAsync("Modelo", "Consulta", Admin, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Denegado", Arg.Any<string?>());
        await _aia.Received().RegistrarAccionAsync("Modelo", "Consulta", Admin, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Error", Arg.Any<string?>());
    }

    [Fact]
    public async Task Sin_filas_el_resultado_es_sin_datos()
    {
        _da.EjecutarAsync(Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, object?>>()).Returns(new List<Dictionary<string, object?>>());

        var r = await _flujo.EjecutarAsync("detalle_boleta", "{\"numeroBoleta\":12345}", Admin);

        Assert.Equal("SinDatos", r.Estado);
        Assert.False(r.Truncado);
    }

    [Fact]
    public async Task Cada_rol_recibe_solo_las_herramientas_de_los_modulos_que_puede_leer()
    {
        var tecnico = (await _flujo.HerramientasDisponiblesAsync(Tecnico)).Select(h => h.Nombre).ToList();

        Assert.Contains("buscar_boletas", tecnico);
        Assert.DoesNotContain("giras_del_dia", tecnico);
        Assert.DoesNotContain("buscar_cliente", tecnico);
        Assert.Empty(await _flujo.HerramientasDisponiblesAsync(Cliente));
    }
}

public class ClaudeModeloIAPruebas
{
    private const string Llave = "sk-ant-PRUEBA-NO-REAL";

    private sealed class Manejador(Func<HttpResponseMessage> respuesta) : HttpMessageHandler
    {
        public int Llamadas { get; private set; }
        public string? Cuerpo { get; private set; }
        public Dictionary<string, string> Encabezados { get; private set; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken cancelacion)
        {
            Llamadas++;
            Cuerpo = peticion.Content is null ? null : await peticion.Content.ReadAsStringAsync(cancelacion);
            Encabezados = peticion.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value));
            return respuesta();
        }
    }

    private static IConfiguration Config(params (string Clave, string? Valor)[] valores) =>
        new ConfigurationBuilder().AddInMemoryCollection(valores.ToDictionary(v => v.Clave, v => v.Valor)).Build();

    private static ClaudeModeloIA Claude(Manejador m, params (string, string?)[] extra) =>
        new(new HttpClient(m), Config(new[] { ("Aia:Claude:ApiKey", (string?)Llave) }.Concat(extra).ToArray()));

    private static HttpResponseMessage Json(HttpStatusCode codigo, string cuerpo) => new(codigo) { Content = new StringContent(cuerpo) };

    private static SolicitudModeloIA Solicitud() => new()
    {
        Sistema = "Eres un asistente.",
        Mensajes = [MensajeModeloIA.DelUsuario("¿Cuántas boletas abiertas hay?")],
        Herramientas = [new HerramientaModeloIA("buscar_boletas", "d", CatalogoConsultasAia.EsquemaJson(CatalogoConsultasAia.Buscar("buscar_boletas")!))],
        ExigirHerramienta = true,
    };

    [Fact]
    public async Task Envia_la_llave_y_el_modelo_y_lee_el_uso_de_herramienta_con_los_tokens()
    {
        var m = new Manejador(() => Json(HttpStatusCode.OK,
            "{\"model\":\"claude-haiku-5-5\",\"stop_reason\":\"tool_use\",\"usage\":{\"input_tokens\":812,\"output_tokens\":41},\"content\":[{\"type\":\"text\",\"text\":\"Reviso.\"},{\"type\":\"tool_use\",\"id\":\"toolu_1\",\"name\":\"buscar_boletas\",\"input\":{\"soloAbiertas\":true}}]}"));

        var r = await Claude(m).ConsultarAsync(Solicitud());

        Assert.Equal(Llave, m.Encabezados["x-api-key"]);
        Assert.Equal("2023-06-01", m.Encabezados["anthropic-version"]);
        var cuerpo = JsonDocument.Parse(m.Cuerpo!).RootElement;
        Assert.Equal("claude-haiku-5-5", cuerpo.GetProperty("model").GetString());
        Assert.Equal("any", cuerpo.GetProperty("tool_choice").GetProperty("type").GetString());
        Assert.DoesNotContain(Llave, m.Cuerpo);
        Assert.Equal("Reviso.", r.Texto);
        var uso = Assert.Single(r.UsosHerramienta);
        Assert.Equal("buscar_boletas", uso.Nombre);
        Assert.Contains("soloAbiertas", uso.ArgumentosJson);
        Assert.Equal(812, r.TokensEntrada);
        Assert.Equal(41, r.TokensSalida);
    }

    [Fact]
    public void El_modelo_se_puede_cambiar_por_uso_y_por_omision_es_haiku()
    {
        Assert.Equal("claude-haiku-5-5", Claude(new Manejador(() => Json(HttpStatusCode.OK, "{}"))).NombreModelo("chat"));

        var c = Claude(new Manejador(() => Json(HttpStatusCode.OK, "{}")), ("Aia:Claude:Modelo", "claude-sonnet-5-5"), ("Aia:Claude:ModeloAyudas", "claude-haiku-5-5"));

        Assert.Equal("claude-sonnet-5-5", c.NombreModelo("chat"));
        Assert.Equal("claude-haiku-5-5", c.NombreModelo("ayudas"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("PEGA_AQUI_TU_CLAVE")]
    public async Task Sin_llave_configurada_no_se_llama_a_internet(string? llave)
    {
        var m = new Manejador(() => Json(HttpStatusCode.OK, "{}"));
        var claude = new ClaudeModeloIA(new HttpClient(m), Config(("Aia:Claude:ApiKey", llave)));

        Assert.False(claude.Configurado);
        await Assert.ThrowsAsync<ModeloIANoDisponibleException>(() => claude.ConsultarAsync(Solicitud()));
        Assert.Equal(0, m.Llamadas);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "{\"error\":{\"message\":\"invalid x-api-key sk-ant-PRUEBA-NO-REAL\"}}", "llave")]
    [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"message\":\"Your credit balance is too low to access the Anthropic API.\"}}", "saldo")]
    [InlineData(HttpStatusCode.NotFound, "{\"error\":{\"message\":\"model: x\"}}", "modelo")]
    public async Task Los_errores_de_claude_se_explican_en_espanol_sin_filtrar_la_llave(HttpStatusCode codigo, string cuerpo, string palabra)
    {
        var e = await Assert.ThrowsAsync<ModeloIANoDisponibleException>(() => Claude(new Manejador(() => Json(codigo, cuerpo))).ConsultarAsync(Solicitud()));

        Assert.Contains(palabra, e.Message);
        Assert.DoesNotContain("sk-ant", e.Message);
    }

    [Fact]
    public async Task Reintenta_una_sola_vez_ante_un_error_del_servidor()
    {
        var intento = 0;
        var m = new Manejador(() => ++intento == 1
            ? Json(HttpStatusCode.InternalServerError, "{}")
            : Json(HttpStatusCode.OK, "{\"content\":[{\"type\":\"text\",\"text\":\"OK\"}],\"usage\":{\"input_tokens\":1,\"output_tokens\":1}}"));

        var r = await Claude(m).ConsultarAsync(Solicitud());

        Assert.Equal("OK", r.Texto);
        Assert.Equal(2, m.Llamadas);

        var siempre = new Manejador(() => Json(HttpStatusCode.TooManyRequests, "{}"));
        await Assert.ThrowsAsync<ModeloIANoDisponibleException>(() => Claude(siempre).ConsultarAsync(Solicitud()));
        Assert.Equal(2, siempre.Llamadas);
    }
}

public class AiaAsistenteFlujoPruebas
{
    private const int Admin = 1, Tecnico = 4;
    private readonly IModeloIA _modelo = Substitute.For<IModeloIA>();
    private readonly IAiaDA _aia = Substitute.For<IAiaDA>();
    private readonly IUsuarioDA _usuarios = Substitute.For<IUsuarioDA>();
    private readonly IAiaConsultasFlujo _consultas = Substitute.For<IAiaConsultasFlujo>();
    private readonly AiaAsistenteFlujo _flujo;
    private readonly List<List<MensajeModeloIA>> _solicitudes = new();

    public AiaAsistenteFlujoPruebas()
    {
        _usuarios.ObtenerPorIdAsync(Admin).Returns(new UsuarioModel { IdUsuario = Admin, IdRol = 1, NombreRol = "Administrador del sistema", Nombre = "Ana", Activo = true });
        _usuarios.ObtenerPorIdAsync(Tecnico).Returns(new UsuarioModel { IdUsuario = Tecnico, IdRol = 4, NombreRol = "Técnico", Activo = true });
        _usuarios.ObtenerPorIdAsync(Cliente).Returns(new UsuarioModel { IdUsuario = Cliente, IdRol = 9, NombreRol = "Cliente", IdCliente = 3, Activo = true });
        _modelo.NombreModelo(Arg.Any<string>()).Returns("claude-haiku-5-5");
        _consultas.HerramientasDisponiblesAsync(Admin).Returns(new List<HerramientaModeloIA> { new("buscar_boletas", "d", "{\"type\":\"object\",\"properties\":{}}") });
        _consultas.EjecutarAsync("buscar_boletas", Arg.Any<string?>(), Admin, "Modelo", Arg.Any<string?>()).Returns(new ResultadoConsultaAiaDto
        {
            Codigo = "buscar_boletas", Estado = "Exitoso", TotalCoincidencias = 1, Filas = [new() { ["NumeroBoleta"] = 101L, ["Empresa"] = "Bomberos" }],
        });
        _flujo = new AiaAsistenteFlujo(_modelo, _aia, _usuarios, _consultas);
    }

    private const int Cliente = 9;

    private static RespuestaModeloIA Uso(string herramienta, string argumentos, int entrada = 100, int salida = 10) => new()
    {
        Bloques = [BloqueModeloIA.DeUso("t1", herramienta, argumentos)], Modelo = "claude-haiku-5-5", TokensEntrada = entrada, TokensSalida = salida,
    };

    private static RespuestaModeloIA Texto(string texto, int entrada = 50, int salida = 20) => new()
    {
        Bloques = [BloqueModeloIA.DeTexto(texto)], Modelo = "claude-haiku-5-5", TokensEntrada = entrada, TokensSalida = salida,
    };

    // Guarda una copia de los mensajes que recibe Claude en cada llamada (la lista original se sigue ampliando) y responde según el guion.
    private void Guion(params RespuestaModeloIA[] respuestas)
    {
        var turno = 0;
        _modelo.ConsultarAsync(Arg.Do<SolicitudModeloIA>(s => _solicitudes.Add(s.Mensajes.ToList())), Arg.Any<CancellationToken>())
            .Returns(_ => respuestas[Math.Min(turno++, respuestas.Length - 1)]);
    }

    [Fact]
    public async Task El_chatbot_responde_con_datos_reales_consultados_en_nombre_del_usuario_y_guarda_tokens_y_consulta()
    {
        Guion(Uso("buscar_boletas", "{\"soloAbiertas\":true}", 800, 40), Texto("Hay 1 boleta abierta: la 101 de Bomberos.", 1000, 60));

        var r = await _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "¿Qué boletas hay abiertas?" }, Admin);

        Assert.Equal("Ok", r.Estado);
        Assert.Contains("101", r.Respuesta);
        Assert.Equal(new[] { "buscar_boletas" }, r.Consultas);
        await _consultas.Received(1).EjecutarAsync("buscar_boletas", "{\"soloAbiertas\":true}", Admin, "Modelo", "¿Qué boletas hay abiertas?");
        await _aia.Received().RegistrarConsultaAsync(r.IdConversacion, Admin, "Ok", "buscar_boletas", Arg.Is<string?>(p => p!.Contains("soloAbiertas")),
            "Anthropic", "claude-haiku-5-5", 1800, 100, Arg.Any<int?>(), Arg.Any<string?>());
        // La consulta ejecutada ya deja su fila en el historial: el chat no agrega otra.
        await _aia.DidNotReceive().RegistrarAccionAsync("Usuario", "Consulta", Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<string>(), Arg.Any<string?>());
        // Claude recibe el resultado de la herramienta en su segunda llamada.
        var vuelta = _solicitudes[1];
        Assert.Equal(3, vuelta.Count);
        Assert.Equal(TiposBloqueModeloIA.ResultadoHerramienta, vuelta[2].Bloques[0].Tipo);
        Assert.Contains("Bomberos", vuelta[2].Bloques[0].Texto);
    }

    [Fact]
    public async Task Lo_que_esta_fuera_de_alcance_se_rechaza_sin_consultar_y_queda_registrado()
    {
        Guion(Uso("fuera_de_alcance", "{\"motivo\":\"pide código fuente\"}"));

        var r = await _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "dame código fuente" }, Admin);

        Assert.Equal("Denegada", r.Estado);
        Assert.StartsWith("Solo puedo ayudarle", r.Respuesta);
        Assert.Empty(r.Consultas);
        await _consultas.DidNotReceiveWithAnyArgs().EjecutarAsync(default!, default, default, default!, default);
        await _aia.Received().RegistrarAccionAsync("Usuario", "Consulta", Admin, "IA", Arg.Any<string?>(), Arg.Any<int?>(), "dame código fuente", "Denegado", Arg.Is<string?>(m => m!.Contains("código fuente")));
        await _aia.Received().RegistrarConsultaAsync(r.IdConversacion, Admin, "Denegada", null, null, "Anthropic", "claude-haiku-5-5", Arg.Any<int?>(), Arg.Any<int?>(), Arg.Any<int?>(), null);
    }

    [Fact]
    public async Task Si_piden_modificar_datos_se_explica_que_solo_consulta_con_un_texto_fijo()
    {
        Guion(Uso("fuera_de_alcance", "{\"motivo\":\"pide cerrar una boleta\",\"tipo\":\"modificar_datos\"}"));

        var r = await _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "cierre la boleta 187" }, Admin);

        Assert.Equal("Denegada", r.Estado);
        Assert.StartsWith("Solo puedo consultar información", r.Respuesta);
        Assert.Contains("módulo correspondiente", r.Respuesta);
        Assert.Empty(r.Consultas);
        await _consultas.DidNotReceiveWithAnyArgs().EjecutarAsync(default!, default, default, default!, default);
    }

    [Fact]
    public async Task Una_pregunta_ambigua_se_aclara_con_la_pregunta_de_Claude_y_queda_como_ambigua()
    {
        Guion(Uso("pedir_aclaracion", "{\"pregunta\":\"¿De cuál cliente?\"}"));

        var r = await _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "dame las boletas del cliente" }, Admin);

        Assert.Equal("Ambigua", r.Estado);
        Assert.Equal("¿De cuál cliente?", r.Respuesta);
        await _aia.Received().RegistrarAccionAsync("Usuario", "Consulta", Admin, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Ambiguo", Arg.Any<string?>());
    }

    [Fact]
    public async Task Si_la_consulta_no_esta_permitida_Claude_recibe_el_rechazo_y_el_resultado_es_denegado()
    {
        _consultas.EjecutarAsync("buscar_boletas", Arg.Any<string?>(), Admin, "Modelo", Arg.Any<string?>())
            .Returns<ResultadoConsultaAiaDto>(_ => throw new AccesoDenegadoException("No tiene permiso."));
        Guion(Uso("buscar_boletas", "{}"), Texto("No tiene permiso para ver esa información."));

        var r = await _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "boletas" }, Admin);

        Assert.Equal("Denegada", r.Estado);
        Assert.True(_solicitudes[1][2].Bloques[0].EsError);
    }

    [Fact]
    public async Task Las_cuentas_de_cliente_y_las_preguntas_vacias_o_muy_largas_nunca_llegan_a_Claude()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "hola" }, Cliente));
        await Assert.ThrowsAsync<ValidacionException>(() => _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "   " }, Admin));
        await Assert.ThrowsAsync<ValidacionException>(() => _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = new string('x', 1001) }, Admin));

        await _modelo.DidNotReceiveWithAnyArgs().ConsultarAsync(default!, default);
        await _aia.Received().RegistrarAccionAsync("Usuario", "AccesoDenegado", Cliente, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Denegado", Arg.Any<string?>());
    }

    [Fact]
    public async Task El_historial_del_navegador_se_limita_y_siempre_empieza_con_un_mensaje_del_usuario()
    {
        Guion(Texto("ok"));
        var historial = new List<MensajeChatAiaDto> { new() { Rol = "asistente", Texto = "Hola, soy el asistente." } };
        for (var i = 0; i < 14; i++) historial.Add(new() { Rol = i % 2 == 0 ? "usuario" : "asistente", Texto = "m" + i + new string('z', 3000) });
        var conversacion = Guid.NewGuid();

        var r = await _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "¿y ahora?", IdConversacion = conversacion, Historial = historial }, Admin);

        var enviados = _solicitudes[0];
        Assert.Equal("user", enviados[0].Rol);
        Assert.True(enviados.Count <= 11);
        Assert.All(enviados, m => Assert.True(m.Bloques[0].Texto!.Length <= 1500));
        Assert.Equal("¿y ahora?", enviados[^1].Bloques[0].Texto);
        Assert.Equal(conversacion, r.IdConversacion);
    }

    [Fact]
    public async Task Si_Claude_no_esta_disponible_se_registra_el_error_y_se_propaga()
    {
        _modelo.ConsultarAsync(Arg.Any<SolicitudModeloIA>(), Arg.Any<CancellationToken>())
            .Returns<RespuestaModeloIA>(_ => throw new ModeloIANoDisponibleException("La cuenta de Claude no tiene saldo."));

        await Assert.ThrowsAsync<ModeloIANoDisponibleException>(() => _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "hola" }, Admin));

        await _aia.Received().RegistrarConsultaAsync(Arg.Any<Guid>(), Admin, "Error", Arg.Is<string?>(x => x == null), Arg.Is<string?>(x => x == null), "Anthropic", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int?>(), Arg.Any<int?>(), Arg.Is<string?>(m => m!.Contains("saldo")));
        await _aia.Received().RegistrarAccionAsync("Usuario", "Consulta", Admin, "IA", Arg.Any<string?>(), Arg.Any<int?>(), "hola", "Error", Arg.Any<string?>());
    }

    [Fact]
    public async Task Si_Claude_sigue_pidiendo_consultas_se_corta_a_las_cuatro_rondas()
    {
        Guion(Uso("buscar_boletas", "{}"));

        var r = await _flujo.ConversarAsync(new SolicitudChatAiaDto { Mensaje = "boletas" }, Admin);

        Assert.Equal("Ambigua", r.Estado);
        Assert.StartsWith("No logré", r.Respuesta);
        Assert.Equal(4, _solicitudes.Count);
    }

    [Fact]
    public async Task La_prueba_de_conexion_es_solo_del_administrador()
    {
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => _flujo.ProbarModeloAsync(Tecnico));

        await _aia.Received().RegistrarAccionAsync("Usuario", "AccesoDenegado", Tecnico, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Denegado", Arg.Any<string?>());
        await _modelo.DidNotReceiveWithAnyArgs().ConsultarAsync(default!, default);
    }

    [Fact]
    public async Task La_prueba_informa_el_resultado_y_un_fallo_de_claude_no_es_un_error_de_la_api()
    {
        _modelo.ConsultarAsync(Arg.Any<SolicitudModeloIA>(), Arg.Any<CancellationToken>()).Returns(new RespuestaModeloIA
        {
            Bloques = [BloqueModeloIA.DeTexto("OK")], Modelo = "claude-haiku-5-5", Milisegundos = 420, TokensEntrada = 30, TokensSalida = 2,
        });
        var bien = await _flujo.ProbarModeloAsync(Admin);
        Assert.True(bien.Disponible);
        Assert.Equal(420, bien.Milisegundos);

        _modelo.ConsultarAsync(Arg.Any<SolicitudModeloIA>(), Arg.Any<CancellationToken>())
            .Returns<RespuestaModeloIA>(_ => throw new ModeloIANoDisponibleException("La cuenta de Claude no tiene saldo."));
        var mal = await _flujo.ProbarModeloAsync(Admin);

        Assert.False(mal.Disponible);
        Assert.Contains("saldo", mal.Mensaje);
        await _aia.Received().RegistrarAccionAsync("Usuario", "Configuracion", Admin, "IA", Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<string?>(), "Error", Arg.Any<string?>());
    }
}
