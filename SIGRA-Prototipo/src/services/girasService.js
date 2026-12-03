import { apiDownload, apiRequest } from "./apiClient";

export const listarBoletasPendientesGiras = () => apiRequest("/giras/boletas-pendientes");

export const obtenerTecnicos = () => apiRequest("/giras/tecnicos");
export const obtenerVehiculos = () => apiRequest("/giras/vehiculos");
export const crearVehiculoGira = (body) => apiRequest("/giras/vehiculos", { method: "POST", body });
export const crearGira = (body) => apiRequest("/giras", { method: "POST", body });
export const consultarHistorialSitioGira = (latitud, longitud) => {
    const consulta = new URLSearchParams({ latitud, longitud });
    return apiRequest(`/giras/sitios-instalacion/historial?${consulta}`);
};
export const crearGiraExpress = (body) => apiRequest("/giras/express", { method: "POST", body });
export const formalizarGiraExpress = (id, body) => apiRequest(`/giras/${id}/formalizar`, { method: "PUT", body });
export const listarGiras = (historial = false) => apiRequest(`/giras?historial=${historial}`);
export const cancelarGira = (id, motivo) => apiRequest(`/giras/${id}`, { method: "DELETE", body: { motivo } });
export const obtenerClientes = () => apiRequest("/giras/clientes");
export const obtenerEquipos = () => apiRequest("/giras/equipos");
export const actualizarEquipos = (id, parada, body) => apiRequest(`/giras/${id}/paradas/${parada}/equipos`, { method: "PUT", body });
export const obtenerConfiguracionGiras = () => apiRequest("/giras/configuracion");
export const guardarConfiguracionGiras = (minutosJornada) => apiRequest("/giras/configuracion", { method: "PUT", body: { minutosJornada } });
export const guardarCoordenadasGira = (id, parada, body) => apiRequest(`/giras/${id}/paradas/${parada}/coordenadas`, { method: "PUT", body });
export const obtenerParadas = (id) => apiRequest(`/giras/${id}/paradas`);
export const obtenerTecnicosGira = (id) => apiRequest(`/giras/${id}/tecnicos`);
export const agregarCliente = (id, body) => apiRequest(`/giras/${id}/clientes`, { method: "POST", body });
export const ordenarParadas = (id, paradas) => apiRequest(`/giras/${id}/paradas/orden`, { method: "PUT", body: { paradas } });
export const quitarCliente = (id, parada) => apiRequest(`/giras/${id}/clientes/${parada}`, { method: "DELETE" });
export const obtenerChecklist = (id) => apiRequest(`/giras/${id}/checklist`);
export const operarGiraTecnico = (id, operacion) => apiRequest(`/giras/${id}/operaciones-tecnico`, { method: "POST", body: operacion });
export const cerrarGira = (id, body) => apiRequest(`/giras/${id}/cerrar`, { method: "POST", body });
export const obtenerResumenEjecutivoGira = (id) => apiRequest(`/giras/${id}/resumen-ejecutivo`);
export const obtenerVentasGira = (id) => apiRequest(`/giras/${id}/ventas`);
export const listarVentasGiras = () => apiRequest("/giras-ventas");
function auditoriaQuery(filtros) {
    const params = new URLSearchParams();
    Object.entries(filtros).forEach(([clave, valor]) => { if (valor !== "" && valor != null) params.set(clave, valor); });
    return params.toString();
}
export const listarAuditoriaGiras = (filtros) => apiRequest(`/giras-auditoria?${auditoriaQuery(filtros)}`);
export const exportarAuditoriaGiras = (filtros, formato) => apiDownload(`/giras-auditoria/exportar?${auditoriaQuery({ ...filtros, formato })}`);
