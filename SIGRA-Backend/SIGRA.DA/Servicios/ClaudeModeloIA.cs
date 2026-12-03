using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Servicios;

namespace SIGRA.DA.Servicios;

// Cliente de la API de mensajes de Claude. Configuración (appsettings.Local.json o variables de entorno Aia__Claude__*):
//   Aia:Claude:ApiKey         llave de la consola de Anthropic (obligatoria; nunca va en el repositorio ni en los registros)
//   Aia:Claude:Modelo         modelo por omisión (claude-haiku-5-5)
//   Aia:Claude:ModeloChat     opcional, modelo solo para el chatbot
//   Aia:Claude:ModeloAyudas   opcional, modelo solo para las ayudas en boletas
//   Aia:Claude:TimeoutSegundos tiempo máximo por llamada (30)
//   Aia:Claude:UrlBase        solo para pruebas (https://api.anthropic.com)
// Si falla por red, límite de uso o error del servidor se reintenta una vez; el resto de los errores no se reintentan.
public class ClaudeModeloIA(HttpClient http, IConfiguration configuracion) : IModeloIA
{
    public const string ModeloPorOmision = "claude-haiku-5-5";
    private const string VersionApi = "2023-06-01";

    private string? Llave => Normalizar(configuracion["Aia:Claude:ApiKey"]);
    public bool Configurado => Llave is not null && !Llave.Contains("PEGA_AQUI", StringComparison.OrdinalIgnoreCase);

    private static string? Normalizar(string? t) => string.IsNullOrWhiteSpace(t) ? null : t.Trim();

    public string NombreModelo(string uso)
    {
        var especifico = uso.Equals("ayudas", StringComparison.OrdinalIgnoreCase) ? configuracion["Aia:Claude:ModeloAyudas"]
            : uso.Equals("chat", StringComparison.OrdinalIgnoreCase) ? configuracion["Aia:Claude:ModeloChat"] : null;
        return Normalizar(especifico) ?? Normalizar(configuracion["Aia:Claude:Modelo"]) ?? ModeloPorOmision;
    }

    public async Task<RespuestaModeloIA> ConsultarAsync(SolicitudModeloIA solicitud, CancellationToken cancelacion = default)
    {
        if (!Configurado)
            throw new ModeloIANoDisponibleException("El asistente no está configurado todavía: falta la llave de Claude en el servidor.");

        var modelo = NombreModelo(solicitud.Uso);
        var cuerpo = ConstruirCuerpo(solicitud, modelo);
        var segundos = int.TryParse(configuracion["Aia:Claude:TimeoutSegundos"], out var s) && s is >= 5 and <= 120 ? s : 30;
        var urlBase = Normalizar(configuracion["Aia:Claude:UrlBase"])?.TrimEnd('/') ?? "https://api.anthropic.com";
        var cronometro = Stopwatch.StartNew();

        for (var intento = 1; ; intento++)
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
            limite.CancelAfter(TimeSpan.FromSeconds(segundos));
            try
            {
                using var peticion = new HttpRequestMessage(HttpMethod.Post, $"{urlBase}/v1/messages")
                {
                    Content = new StringContent(cuerpo, Encoding.UTF8, "application/json"),
                };
                peticion.Headers.Add("x-api-key", Llave!);
                peticion.Headers.Add("anthropic-version", VersionApi);
                peticion.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                using var respuesta = await http.SendAsync(peticion, limite.Token);
                var texto = await respuesta.Content.ReadAsStringAsync(limite.Token);
                if (respuesta.IsSuccessStatusCode) return Leer(texto, modelo, cronometro.ElapsedMilliseconds);

                if (intento == 1 && Reintentable(respuesta.StatusCode))
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), cancelacion);
                    continue;
                }
                throw new ModeloIANoDisponibleException(MensajeDeError(respuesta.StatusCode, texto));
            }
            catch (OperationCanceledException) when (!cancelacion.IsCancellationRequested)
            {
                if (intento == 1) continue;
                throw new ModeloIANoDisponibleException("El asistente tardó demasiado en responder. Intente de nuevo en un momento.");
            }
            catch (HttpRequestException ex)
            {
                if (intento == 1) { await Task.Delay(TimeSpan.FromSeconds(2), cancelacion); continue; }
                throw new ModeloIANoDisponibleException("No se pudo conectar con el asistente. Revise la conexión a internet del servidor.", ex);
            }
        }
    }

    private static bool Reintentable(HttpStatusCode codigo) =>
        codigo == HttpStatusCode.TooManyRequests || (int)codigo >= 500;

    // Mensajes para el usuario: no incluyen la llave ni el contenido de la solicitud.
    private static string MensajeDeError(HttpStatusCode codigo, string cuerpo)
    {
        var detalle = "";
        try { detalle = JsonNode.Parse(cuerpo)?["error"]?["message"]?.GetValue<string>() ?? ""; } catch { /* cuerpo que no es JSON */ }
        if (detalle.Contains("credit balance", StringComparison.OrdinalIgnoreCase))
            return "La cuenta de Claude no tiene saldo. Hay que recargarla en la consola de Anthropic.";
        return codigo switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "La llave de Claude no es válida o no tiene permiso. Revise Aia:Claude:ApiKey.",
            HttpStatusCode.NotFound => "El modelo configurado no existe o la cuenta no tiene acceso a él. Revise Aia:Claude:Modelo.",
            HttpStatusCode.TooManyRequests => "Se superó el límite de uso de Claude. Intente de nuevo en un momento.",
            HttpStatusCode.BadRequest => "Claude rechazó la solicitud" + (detalle.Length > 0 ? ": " + Recortar(detalle, 200) : "."),
            _ => "El asistente no está disponible en este momento. Intente de nuevo más tarde.",
        };
    }

    private static string Recortar(string t, int max) => t.Length <= max ? t : t[..max] + "…";

    internal static string ConstruirCuerpo(SolicitudModeloIA s, string modelo)
    {
        var raiz = new JsonObject { ["model"] = modelo, ["max_tokens"] = Math.Clamp(s.MaxTokens, 16, 4096) };
        if (!string.IsNullOrWhiteSpace(s.Sistema)) raiz["system"] = s.Sistema;

        var mensajes = new JsonArray();
        foreach (var m in s.Mensajes)
        {
            var bloques = new JsonArray();
            foreach (var b in m.Bloques)
            {
                switch (b.Tipo)
                {
                    case TiposBloqueModeloIA.UsoHerramienta:
                        bloques.Add(new JsonObject
                        {
                            ["type"] = "tool_use", ["id"] = b.Id, ["name"] = b.Nombre,
                            ["input"] = JsonNode.Parse(string.IsNullOrWhiteSpace(b.ArgumentosJson) ? "{}" : b.ArgumentosJson),
                        });
                        break;
                    case TiposBloqueModeloIA.ResultadoHerramienta:
                        var resultado = new JsonObject { ["type"] = "tool_result", ["tool_use_id"] = b.Id, ["content"] = b.Texto ?? "" };
                        if (b.EsError) resultado["is_error"] = true;
                        bloques.Add(resultado);
                        break;
                    default:
                        bloques.Add(new JsonObject { ["type"] = "text", ["text"] = b.Texto ?? "" });
                        break;
                }
            }
            mensajes.Add(new JsonObject { ["role"] = m.Rol, ["content"] = bloques });
        }
        raiz["messages"] = mensajes;

        if (s.Herramientas.Count > 0)
        {
            var herramientas = new JsonArray();
            foreach (var h in s.Herramientas)
                herramientas.Add(new JsonObject { ["name"] = h.Nombre, ["description"] = h.Descripcion, ["input_schema"] = JsonNode.Parse(h.EsquemaJson) });
            raiz["tools"] = herramientas;
            raiz["tool_choice"] = new JsonObject { ["type"] = s.ExigirHerramienta ? "any" : "auto" };
        }
        return raiz.ToJsonString();
    }

    internal static RespuestaModeloIA Leer(string json, string modelo, long milisegundos)
    {
        JsonNode? raiz;
        try { raiz = JsonNode.Parse(json); }
        catch (JsonException ex) { throw new ModeloIANoDisponibleException("La respuesta del asistente no se pudo leer.", ex); }
        if (raiz is null) throw new ModeloIANoDisponibleException("La respuesta del asistente llegó vacía.");

        var bloques = new List<BloqueModeloIA>();
        foreach (var nodo in raiz["content"]?.AsArray() ?? new JsonArray())
        {
            switch (nodo?["type"]?.GetValue<string>())
            {
                case "text":
                    bloques.Add(BloqueModeloIA.DeTexto(nodo["text"]?.GetValue<string>() ?? ""));
                    break;
                case "tool_use":
                    bloques.Add(BloqueModeloIA.DeUso(nodo["id"]?.GetValue<string>() ?? "", nodo["name"]?.GetValue<string>() ?? "",
                        nodo["input"]?.ToJsonString() ?? "{}"));
                    break;
            }
        }
        return new RespuestaModeloIA
        {
            Bloques = bloques,
            Modelo = raiz["model"]?.GetValue<string>() ?? modelo,
            MotivoParada = raiz["stop_reason"]?.GetValue<string>() ?? "",
            TokensEntrada = raiz["usage"]?["input_tokens"]?.GetValue<int>() ?? 0,
            TokensSalida = raiz["usage"]?["output_tokens"]?.GetValue<int>() ?? 0,
            Milisegundos = milisegundos,
        };
    }
}
