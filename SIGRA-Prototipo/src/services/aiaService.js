import { apiRequest } from "./apiClient";

// ---------- Agente de IA (AIA-005 a 010) ----------
function query(params) {
    const usp = new URLSearchParams();
    Object.entries(params).forEach(([k, v]) => {
        if (v !== undefined && v !== null && v !== "" && v !== false) usp.set(k, v);
    });
    const texto = usp.toString();
    return texto ? `?${texto}` : "";
}

// Reglas configurables (solo administrador)
export const listarReglasAia = () => apiRequest("/aia/reglas");
export const listarUsuariosResponsablesAia = () => apiRequest("/aia/usuarios");
export const probarModeloAia = () => apiRequest("/aia/modelo/probar", { method: "POST" });
export const conversarAia = (cuerpo) => apiRequest("/aia/chat", { method: "POST", body: cuerpo });

// Ayudas del asistente en una boleta (AIA-002, 003 y 004)
export const listarAyudasBoletaAia = (idTicket) => apiRequest(`/aia/boletas/${idTicket}/ayudas`);
export const generarAyudasBoletaAia = (idTicket) => apiRequest(`/aia/boletas/${idTicket}/ayudas`, { method: "POST" });
export const decidirAyudaAia = (idSugerencia, cuerpo) => apiRequest(`/aia/ayudas/${idSugerencia}/decidir`, { method: "POST", body: cuerpo });
export const historialReglaAia = (codigo) => apiRequest(`/aia/reglas/${encodeURIComponent(codigo)}/historial`);
export const guardarReglaAia = (codigo, cuerpo) => apiRequest(`/aia/reglas/${encodeURIComponent(codigo)}`, { method: "PUT", body: cuerpo });
export const probarReglaAia = (codigo, parametros) =>
    apiRequest(`/aia/reglas/${encodeURIComponent(codigo)}/probar`, { method: "POST", body: { parametrosJson: parametros ? JSON.stringify(parametros) : null } });

// Historial del agente (solo administrador)
export const FILTROS_HISTORIAL_VACIOS = { tipoAccion: "", origen: "", resultado: "", modulo: "", confianzaMin: "", confianzaMax: "", desde: "", hasta: "" };
export const consultarHistorialAia = (filtros, pagina, tamanoPagina) => apiRequest(`/aia/historial${query({ ...filtros, pagina, tamanoPagina })}`);
export const obtenerEventoAia = (id) => apiRequest(`/aia/historial/${id}`);

// Revisión del administrador (AIA-009). Sin estado de revisión devuelve lo que falta por revisar.
export const listarRevisionAia = (revisionEstado, pagina, tamanoPagina) => apiRequest(`/aia/revision${query({ revisionEstado, pagina, tamanoPagina })}`);
export const revisarSugerenciaAia = (id, cuerpo) => apiRequest(`/aia/sugerencias/${id}/revisar`, { method: "POST", body: cuerpo });

// Avisos para cada responsable (AIA-005 y AIA-007): el servidor devuelve solo los que su rol puede ver
export const listarAvisosAia = (estado, pagina, tamanoPagina) => apiRequest(`/aia/avisos${query({ estado, pagina, tamanoPagina })}`);
export const decidirAvisoAia = (id, cuerpo) => apiRequest(`/aia/avisos/${id}/decidir`, { method: "POST", body: cuerpo });

export const ejecutarDeteccionesAia = () => apiRequest("/aia/detecciones/ejecutar", { method: "POST" });
