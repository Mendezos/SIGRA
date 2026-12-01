import { apiDownload, apiRequest } from "./apiClient";

const consulta = (params) => {
    const usp = new URLSearchParams(Object.entries(params).filter(([, v]) => v !== "" && v !== null && v !== undefined));
    return usp.toString();
};

export const exportarDashboardTecnico = (params) => apiDownload(`/reporte-tecnico?${consulta(params)}`);
export const obtenerProgramacion = () => apiRequest("/reporte-tecnico/programacion");
export const guardarProgramacion = (datos) => apiRequest("/reporte-tecnico/programacion", { method: "PUT", body: datos });
export const cancelarProgramacion = () => apiRequest("/reporte-tecnico/programacion", { method: "DELETE" });
export const enviarReporteAhora = () => apiRequest("/reporte-tecnico/programacion/enviar", { method: "POST" });
