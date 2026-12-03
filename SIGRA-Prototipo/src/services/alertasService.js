import { apiRequest } from "./apiClient";

// ---------- Alertas unificadas (DAR-003, 018 y 019) ----------
export const listarAlertas = () => apiRequest("/alertas");
export const atenderAlerta = (clave, nota) => apiRequest("/alertas/atender", { method: "POST", body: { clave, nota } });
export const listarVistas = () => apiRequest("/alertas/vistas");
export const guardarVista = (nombre, filtros) => apiRequest("/alertas/vistas", { method: "POST", body: { nombre, filtros: JSON.stringify(filtros) } });
export const eliminarVista = (id) => apiRequest(`/alertas/vistas/${id}`, { method: "DELETE" });

// AIA-006: cambio manual de prioridad (se conserva la calculada y el motivo queda en el historial del agente)
export const ajustarPrioridadAlerta = (clave, nivel, motivo) => apiRequest("/alertas/prioridad", { method: "POST", body: { clave, nivel, motivo } });
