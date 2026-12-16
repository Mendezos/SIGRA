using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dapper;
using SIGRA.Abstracciones.Dtos;

namespace SIGRA.DA.Repositorios;

/// <summary>
/// Convierte el detalle técnico (JSON con identificadores) de la bitácora de giras en líneas que entiende cualquier persona:
/// nombres de técnicos, placas, empresas y equipos en lugar de números, y fechas en hora de Costa Rica.
/// </summary>
internal static class DescripcionAuditoriaGiras
{
    private static readonly Dictionary<string, string> Acciones = new()
    {
        ["Crear"] = "Gira creada",
        ["Crear express"] = "Gira express creada",
        ["Formalizar express"] = "Gira express formalizada",
        ["Cancelar"] = "Gira cancelada",
        ["Cerrar"] = "Gira cerrada",
        ["Checklist"] = "Checklist de equipos confirmado",
        ["Iniciar"] = "Salida de la gira registrada",
        ["Llegada"] = "Llegada a un cliente registrada",
        ["Regreso"] = "Regreso de un técnico registrado",
        ["Agregar cliente"] = "Cliente agregado a la gira",
        ["Quitar cliente"] = "Cliente quitado de la gira",
        ["Ordenar paradas"] = "Orden de las paradas cambiado",
        ["Actualizar equipos"] = "Equipos de la visita actualizados",
        ["Agregar equipo"] = "Equipo agregado a la visita",
        ["Coordenadas cliente"] = "Ubicación del cliente actualizada",
        ["Configurar jornada"] = "Jornada de trabajo configurada",
        ["Crear vehículo"] = "Vehículo registrado",
    };

    // Clave (en minúsculas) -> etiqueta. Lo que no esté aquí no se muestra nunca.
    private static readonly Dictionary<string, string> Etiquetas = new()
    {
        ["estado"] = "Estado", ["nombre"] = "Nombre", ["tipo"] = "Tipo", ["objetivo"] = "Objetivo",
        ["fechainicio"] = "Fecha de inicio", ["fechasalidareal"] = "Salida real", ["fecharegresoreal"] = "Regreso real",
        ["fechallegada"] = "Llegada", ["fecharegreso"] = "Regreso", ["fecha"] = "Fecha", ["salida"] = "Salida", ["regreso"] = "Regreso",
        ["minutosestimados"] = "Duración estimada", ["boletaspendientes"] = "Boletas sin cerrar",
        ["motivoboletasabiertas"] = "Motivo por el que quedaron abiertas", ["tecnicossinregreso"] = "Técnicos sin regreso registrado",
        ["excepcionregreso"] = "Excepción de regreso", ["observaciones"] = "Observaciones", ["incidentes"] = "Incidentes",
        ["atencionadicional"] = "Atención adicional", ["ventas"] = "Ventas", ["motivo"] = "Motivo", ["usuario"] = "Usuario",
        ["idvehiculo"] = "Vehículo", ["tecnicos"] = "Técnicos", ["equipos"] = "Equipos", ["idcliente"] = "Cliente",
        ["ordenvisita"] = "Orden de visita", ["sitioinstalacion"] = "Sitio de instalación", ["latitud"] = "Latitud", ["longitud"] = "Longitud",
        ["idgiraprevia"] = "Gira previa", ["idequipoprevio"] = "Equipo previo", ["item"] = "Elemento del checklist",
        ["confirmado"] = "Confirmado", ["idequipo"] = "Equipo", ["parada"] = "Cliente de la parada", ["tecnico"] = "Técnico",
        ["tecnicoanterior"] = "Técnico anterior", ["tecnicoresponsable"] = "Técnico responsable", ["idtecnicoresponsable"] = "Técnico responsable",
        ["idtecnico"] = "Técnico", ["formalizada"] = "Formalizada", ["minutosanteriores"] = "Jornada anterior", ["minutosnuevos"] = "Jornada nueva",
        ["placa"] = "Placa", ["descripcion"] = "Descripción",
    };

    private static readonly HashSet<string> ClavesUsuario = new()
    { "usuario", "tecnico", "tecnicoanterior", "tecnicoresponsable", "idtecnicoresponsable", "idtecnico" };

    private static readonly HashSet<string> ClavesFecha = new()
    { "fechasalidareal", "fecharegresoreal", "fechallegada", "fecharegreso", "fecha", "salida", "regreso" };

    private static readonly HashSet<string> ClavesMinutos = new() { "minutosestimados", "minutosanteriores", "minutosnuevos" };

    public sealed class Par { public int Id { get; set; } public string? Texto { get; set; } }

    private sealed class Catalogos
    {
        public Dictionary<int, string> Usuarios { get; } = new();
        public Dictionary<int, string> Vehiculos { get; } = new();
        public Dictionary<int, string> Clientes { get; } = new();
        public Dictionary<int, string> Paradas { get; } = new();
        public Dictionary<int, string> Equipos { get; } = new();
        public Dictionary<int, string> Giras { get; } = new();
    }

    private sealed class Ids
    {
        public HashSet<int> Usuarios { get; } = new();
        public HashSet<int> Vehiculos { get; } = new();
        public HashSet<int> Clientes { get; } = new();
        public HashSet<int> Paradas { get; } = new();
        public HashSet<int> Equipos { get; } = new();
        public HashSet<int> Giras { get; } = new();
    }

    public static async Task CompletarAsync(IDbConnection c, List<AuditoriaGiraDto> eventos)
    {
        var raices = new Dictionary<long, JsonObject>();
        var ids = new Ids();
        foreach (var e in eventos)
        {
            e.AccionTexto = Acciones.GetValueOrDefault(e.Accion, e.Accion);
            if (string.IsNullOrWhiteSpace(e.Detalle)) continue;
            try
            {
                if (JsonNode.Parse(e.Detalle) is JsonObject raiz)
                {
                    raices[e.IdAuditoria] = raiz;
                    Recolectar(raiz, null, ids);
                }
            }
            catch (JsonException) { /* detalle que no es JSON: no se muestra */ }
        }

        var cat = new Catalogos();
        await Cargar(c, cat.Usuarios, "SELECT IdUsuario AS Id, Nombre AS Texto FROM Usuario WHERE IdUsuario IN @Ids", ids.Usuarios);
        await Cargar(c, cat.Vehiculos, "SELECT IdVehiculo AS Id, Placa + COALESCE(N' · ' + Descripcion, N'') AS Texto FROM Vehiculo WHERE IdVehiculo IN @Ids", ids.Vehiculos);
        await Cargar(c, cat.Clientes, "SELECT IdCliente AS Id, Empresa AS Texto FROM Cliente WHERE IdCliente IN @Ids", ids.Clientes);
        await Cargar(c, cat.Paradas, "SELECT gc.IdGiraCliente AS Id, cl.Empresa AS Texto FROM GiraCliente gc JOIN Cliente cl ON cl.IdCliente = gc.IdCliente WHERE gc.IdGiraCliente IN @Ids", ids.Paradas);
        await Cargar(c, cat.Equipos, "SELECT e.IdEquipo AS Id, m.Marca + N' ' + m.Modelo + N' (serie ' + e.NumeroSerie + N')' AS Texto FROM Equipo e JOIN ModeloEquipo m ON m.IdModelo = e.IdModelo WHERE e.IdEquipo IN @Ids", ids.Equipos);
        await Cargar(c, cat.Giras, "SELECT IdGira AS Id, dbo.fn_CodigoGira(IdGira) AS Texto FROM Gira WHERE IdGira IN @Ids", ids.Giras);

        foreach (var e in eventos)
        {
            if (raices.TryGetValue(e.IdAuditoria, out var raiz)) e.Lineas = Construir(e.Accion, raiz, cat);
            // El JSON técnico no sale del servidor: solo el texto ya traducido.
            e.Detalle = null;
        }
    }

    private static async Task Cargar(IDbConnection c, Dictionary<int, string> destino, string sql, HashSet<int> ids)
    {
        if (ids.Count == 0) return;
        foreach (var p in await c.QueryAsync<Par>(sql, new { Ids = ids.ToArray() }))
            destino[p.Id] = p.Texto ?? "";
    }

    private static int? Entero(JsonNode? n) =>
        n is JsonValue v && v.TryGetValue<int>(out var i) ? i : null;

    private static string? Cadena(JsonNode? n) =>
        n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static JsonNode? Prop(JsonObject o, string claveMinuscula)
    {
        foreach (var kv in o)
            if (string.Equals(kv.Key, claveMinuscula, StringComparison.OrdinalIgnoreCase)) return kv.Value;
        return null;
    }

    private static void Recolectar(JsonNode? nodo, string? padre, Ids ids)
    {
        if (nodo is JsonObject obj)
        {
            foreach (var kv in obj)
            {
                var k = kv.Key.ToLowerInvariant();
                var v = kv.Value;
                if (ClavesUsuario.Contains(k)) { if (Entero(v) is int u) ids.Usuarios.Add(u); }
                else if (k == "idvehiculo") { if (Entero(v) is int x) ids.Vehiculos.Add(x); }
                else if (k == "idcliente") { if (Entero(v) is int cl) ids.Clientes.Add(cl); }
                else if (k == "parada") { if (Entero(v) is int p) ids.Paradas.Add(p); }
                else if (k == "idequipo" || k == "idequipoprevio") { if (Entero(v) is int eq) ids.Equipos.Add(eq); }
                else if (k == "idgiraprevia") { if (Entero(v) is int g) ids.Giras.Add(g); }
                else if (k == "id")
                {
                    if (Entero(v) is int i) { if (padre == "tecnicos") ids.Usuarios.Add(i); else ids.Paradas.Add(i); }
                }
                Recolectar(v, k, ids);
            }
        }
        else if (nodo is JsonArray arr)
        {
            foreach (var item in arr)
            {
                if (padre == "tecnicos" && Entero(item) is int t) ids.Usuarios.Add(t);
                else Recolectar(item, padre, ids);
            }
        }
    }

    // ---------- Texto ----------

    private static string Fecha(string clave, string texto)
    {
        if (!DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var f)) return texto;
        var tieneHora = texto.Contains('T') || texto.Contains(' ');
        // Las fechas guardadas son UTC; "fechainicio" ya se guarda en hora de Costa Rica.
        if (tieneHora && clave != "fechainicio") f = f.AddHours(-6);
        if (!tieneHora || (f.Hour == 0 && f.Minute == 0 && clave == "fechainicio")) return f.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var h = f.Hour % 12 == 0 ? 12 : f.Hour % 12;
        return $"{f.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)} {h}:{f.ToString("mm", CultureInfo.InvariantCulture)} {(f.Hour < 12 ? "a. m." : "p. m.")}";
    }

    private static string Duracion(int minutos)
    {
        if (minutos < 60) return $"{minutos} min";
        var h = minutos / 60;
        var r = minutos % 60;
        return r == 0 ? $"{h} h" : $"{h} h {r} min";
    }

    private static string Nombre(Dictionary<int, string> d, int? id) =>
        id is int i && d.TryGetValue(i, out var t) && !string.IsNullOrWhiteSpace(t) ? t : "No disponible";

    private static string Unir(IEnumerable<string> textos, int maximo = 8)
    {
        var lista = textos.ToList();
        if (lista.Count == 0) return "Ninguno";
        return lista.Count <= maximo
            ? string.Join(", ", lista)
            : string.Join(", ", lista.Take(maximo)) + $" y {lista.Count - maximo} más";
    }

    private static List<string> NombresEquipos(JsonNode? lista, Catalogos cat)
    {
        var r = new List<string>();
        if (lista is JsonArray arr)
            foreach (var item in arr)
                if (item is JsonObject o) r.Add(Nombre(cat.Equipos, Entero(Prop(o, "idequipo"))));
        return r;
    }

    /// <summary>Devuelve el texto de un valor, o null si no hay nada que mostrar.</summary>
    private static string? Valor(string clave, JsonNode? v, Catalogos cat)
    {
        if (v is null) return null;
        if (v is JsonArray arr)
        {
            switch (clave)
            {
                case "tecnicos":
                    return Unir(arr.Select(x => x is JsonObject o ? Nombre(cat.Usuarios, Entero(Prop(o, "id"))) : Nombre(cat.Usuarios, Entero(x))));
                case "equipos":
                    return Unir(NombresEquipos(arr, cat));
                case "ventas":
                    if (arr.Count == 0) return "Sin ventas";
                    return string.Join("; ", arr.OfType<JsonObject>().Select(o =>
                    {
                        var monto = Prop(o, "monto") is JsonValue m && m.TryGetValue<decimal>(out var dec)
                            ? " · ₡" + dec.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ') : "";
                        return $"{Nombre(cat.Clientes, Entero(Prop(o, "idcliente")))} · {Nombre(cat.Equipos, Entero(Prop(o, "idequipo")))} × {Entero(Prop(o, "cantidad")) ?? 1}{monto}";
                    }));
                default:
                    return null;
            }
        }
        if (v is JsonObject) return null;

        if (v is JsonValue jv)
        {
            if (jv.TryGetValue<bool>(out var b)) return b ? "Sí" : "No";
            var entero = Entero(v);
            if (ClavesUsuario.Contains(clave)) return entero is null ? null : Nombre(cat.Usuarios, entero);
            if (clave == "idvehiculo") return entero is null ? null : Nombre(cat.Vehiculos, entero);
            if (clave == "idcliente") return entero is null ? null : Nombre(cat.Clientes, entero);
            if (clave == "parada") return entero is null ? null : Nombre(cat.Paradas, entero);
            if (clave == "idequipo" || clave == "idequipoprevio") return entero is null ? null : Nombre(cat.Equipos, entero);
            if (clave == "idgiraprevia") return entero is null ? null : Nombre(cat.Giras, entero);
            if (ClavesMinutos.Contains(clave)) return entero is null ? null : Duracion(entero.Value);
            var texto = Cadena(v);
            if (texto is not null)
            {
                if (string.IsNullOrWhiteSpace(texto)) return null;
                if (ClavesFecha.Contains(clave) || clave == "fechainicio") return Fecha(clave, texto);
                return texto;
            }
            return v.ToJsonString().Trim('"');
        }
        return null;
    }

    private static string? ClaveReconocida(string clave) => Etiquetas.ContainsKey(clave) ? clave : null;

    private static string Orden(JsonNode? lista, Catalogos cat) =>
        lista is JsonArray arr
            ? string.Join(" · ", arr.OfType<JsonObject>().Select(o => $"{Entero(Prop(o, "orden"))}. {Nombre(cat.Paradas, Entero(Prop(o, "id")))}"))
            : "";

    private static List<LineaAuditoriaDto> Construir(string accion, JsonObject raiz, Catalogos cat)
    {
        var lineas = new List<LineaAuditoriaDto>();
        void Dato(string clave, JsonNode? v)
        {
            if (ClaveReconocida(clave) is null) return;
            var t = Valor(clave, v, cat);
            if (t is not null) lineas.Add(new LineaAuditoriaDto { Etiqueta = Etiquetas[clave], Valor = t });
        }

        JsonNode? antes = null, despues = null;
        foreach (var kv in raiz)
        {
            var k = kv.Key.ToLowerInvariant();
            if (k == "antes") antes = kv.Value;
            else if (k == "despues") despues = kv.Value;
            else Dato(k, kv.Value);
        }

        if (antes is JsonArray || despues is JsonArray)
        {
            if (accion == "Ordenar paradas")
            {
                lineas.Add(new LineaAuditoriaDto { Etiqueta = "Orden de las paradas", Antes = Orden(antes, cat), Valor = Orden(despues, cat) });
                return lineas;
            }
            var a = NombresEquipos(antes, cat);
            var d = NombresEquipos(despues, cat);
            var agregados = d.Except(a).ToList();
            var quitados = a.Except(d).ToList();
            if (agregados.Count > 0) lineas.Add(new LineaAuditoriaDto { Etiqueta = "Equipos agregados a la visita", Valor = Unir(agregados) });
            if (quitados.Count > 0) lineas.Add(new LineaAuditoriaDto { Etiqueta = "Equipos quitados de la visita", Valor = Unir(quitados) });
            if (agregados.Count == 0 && quitados.Count == 0) lineas.Add(new LineaAuditoriaDto { Etiqueta = "Equipos de la visita", Valor = "Sin cambios" });
            return lineas;
        }

        var objAntes = antes as JsonObject;
        var objDespues = despues as JsonObject;
        var origen = objDespues ?? objAntes;
        if (origen is null) return lineas;

        foreach (var kv in origen)
        {
            var clave = kv.Key.ToLowerInvariant();
            if (ClaveReconocida(clave) is null) continue;
            var nuevo = Valor(clave, kv.Value, cat);

            // Con "antes" y "después": si el campo tenía un valor distinto, se muestra como cambio.
            if (objAntes is not null && objDespues is not null && Prop(objAntes, clave) is JsonNode previoNodo)
            {
                var previo = Valor(clave, previoNodo, cat);
                if (previo is not null && previo != nuevo)
                {
                    lineas.Add(new LineaAuditoriaDto { Etiqueta = Etiquetas[clave], Antes = previo, Valor = nuevo ?? "Sin dato" });
                    continue;
                }
            }
            if (nuevo is not null) lineas.Add(new LineaAuditoriaDto { Etiqueta = Etiquetas[clave], Valor = nuevo });
        }
        return lineas;
    }
}
