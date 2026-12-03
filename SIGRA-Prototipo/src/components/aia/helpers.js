import { formatearFechaHora } from "../../utils/format";

// Las marcas de tiempo del agente llegan en UTC: se muestran en hora de Costa Rica.
export const fechaHoraAia = (valor) => formatearFechaHora(valor, "—");
export const guion = (valor) => (valor === null || valor === undefined || valor === "" ? "—" : valor);
// Fechas "yyyy-MM-dd" que ya vienen en hora local (dentro del detalle de un aviso).
export const fechaDia = (valor) => String(valor ?? "").slice(0, 10).split("-").reverse().join("/");

export function leerPayload(json) {
    try {
        return json ? JSON.parse(json) : null;
    } catch {
        return null;
    }
}

export const TIPOS_AVISO = {
    FallaRepetida: "Falla repetida",
    ClienteAnomalias: "Cliente con muchos reportes",
    Clasificacion: "Clasificación sugerida",
    Asignacion: "Asignación sugerida",
    BorradorReporte: "Borrador de reporte",
    CasoSimilar: "Caso similar",
};
export const nombreTipoAviso = (tipo) => TIPOS_AVISO[tipo] ?? tipo;

export const TONO_ESTADO = { Pendiente: "warning", Aceptada: "positive", Atendida: "positive", Rechazada: "negative", Expirada: "neutral" };
export const TONO_RESULTADO = { Exitoso: "positive", Denegado: "negative", SinDatos: "neutral", Ambiguo: "warning", Pendiente: "warning", Error: "negative" };
export const NOMBRE_RESULTADO = { Exitoso: "Exitoso", Denegado: "Denegado", SinDatos: "Sin datos", Ambiguo: "Ambiguo", Pendiente: "Pendiente", Error: "Error" };
export const RESULTADOS = Object.entries(NOMBRE_RESULTADO).map(([value, label]) => ({ value, label }));

export const TIPOS_ACCION = [
    { value: "Consulta", label: "Consulta" },
    { value: "Reporte", label: "Reporte" },
    { value: "Alerta", label: "Alerta" },
    { value: "Sugerencia", label: "Sugerencia" },
    { value: "Prioridad", label: "Cambio de prioridad" },
    { value: "Borrador", label: "Borrador" },
    { value: "Decision", label: "Decisión" },
    { value: "Configuracion", label: "Configuración de reglas" },
    { value: "Revision", label: "Revisión" },
    { value: "AccesoDenegado", label: "Acceso denegado" },
];
export const nombreTipoAccion = (tipo) => TIPOS_ACCION.find((t) => t.value === tipo)?.label ?? tipo;

export const ORIGENES = [
    { value: "Regla", label: "Regla automática" },
    { value: "Modelo", label: "Modelo de IA" },
    { value: "Usuario", label: "Persona" },
];
export const nombreOrigen = (origen) => ORIGENES.find((o) => o.value === origen)?.label ?? origen;

export const DECISIONES_FALLA = [
    { value: "ContinuarServicio", label: "Continuar el servicio" },
    { value: "SolicitarBaja", label: "Solicitar la baja del equipo" },
    { value: "RevisionEspecial", label: "Pedir una revisión especial" },
];
export const nombreDecision = (decision) => DECISIONES_FALLA.find((d) => d.value === decision)?.label ?? decision;

// Nombre entendible de cada parámetro configurable de las reglas.
export const PARAMETROS = {
    umbralFallas: { label: "Fallas mínimas para avisar", ayuda: "Cantidad de reparaciones o garantías de un mismo equipo." },
    umbralTickets: { label: "Reportes mínimos para avisar", ayuda: "Cantidad de boletas de un mismo cliente." },
    periodoAnalisisDias: { label: "Período de análisis (días)", ayuda: "Cuántos días hacia atrás se revisan." },
    umbralConfianza: { label: "Confianza mínima (%)", ayuda: "Por debajo de este valor la respuesta queda para revisión." },
    pesoUrgencia: { label: "Puntos por nivel de urgencia", ayuda: "Se multiplica por la urgencia de la alerta (1 a 3)." },
    pesoDiaAtraso: { label: "Puntos por día de atraso" },
    topeDiasAtraso: { label: "Tope de días de atraso", ayuda: "Más días que este tope ya no suman puntos." },
    umbralCritica: { label: "Puntaje mínimo para Crítica" },
    umbralAlta: { label: "Puntaje mínimo para Alta" },
    umbralMedia: { label: "Puntaje mínimo para Media" },
};
export const nombreParametro = (clave) => PARAMETROS[clave]?.label ?? clave;
