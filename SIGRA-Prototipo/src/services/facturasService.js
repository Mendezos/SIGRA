import { apiDownload, apiRequest } from "./apiClient";

export const pdfFactura = (id) => apiDownload(`/facturas/${id}/pdf`);

export const listarFacturas = () => apiRequest("/facturas");

export const registrarFactura = (datos) =>
    apiRequest("/facturas", { method: "POST", body: datos });

export const cambiarEstadoCobro = (id, datos) =>
    apiRequest(`/facturas/${id}/estado-cobro`, {
        method: "PATCH",
        body: datos,
    });
