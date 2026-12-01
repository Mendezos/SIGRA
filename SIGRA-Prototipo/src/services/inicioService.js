import { apiDownload, apiRequest } from "./apiClient";

export const obtenerInicio = () => apiRequest("/inicio");
export const tiposInforme = () => apiRequest("/informes/tipos");
export const listarInformes = () => apiRequest("/informes");
export const verInforme = (solicitud) => apiRequest("/informes/vista", { method: "POST", body: solicitud });
export const generarInforme = (solicitud) => apiDownload("/informes", { method: "POST", body: solicitud });
export const descargarInforme = (id) => apiDownload(`/informes/${id}/archivo`);

export function guardarArchivo(blob, nombre) {
    const url = URL.createObjectURL(blob);
    const enlace = document.createElement("a");
    enlace.href = url;
    enlace.download = nombre;
    enlace.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}
