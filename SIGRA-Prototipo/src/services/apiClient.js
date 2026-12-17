const BASE_URL = import.meta.env.VITE_API_URL ?? "http://localhost:5044/api";

export const TOKEN_KEY = "sigra_token";

export function getToken() {
    return localStorage.getItem(TOKEN_KEY);
}

export function setToken(token) {
    localStorage.setItem(TOKEN_KEY, token);
}

export function clearToken() {
    localStorage.removeItem(TOKEN_KEY);
}

// Mensaje claro cuando el servidor responde sin texto propio: nunca "error inesperado" para un caso conocido.
function mensajePorEstado(status, porDefecto) {
    switch (status) {
        case 400: return "Revise los datos ingresados: hay campos incompletos o con un formato no válido.";
        case 403: return "Acceso denegado: su rol no tiene permiso para realizar esta acción.";
        case 404: return "No se encontró el registro solicitado. Puede que se haya eliminado o que la dirección no sea correcta.";
        case 409: return "El registro cambió o ya existe. Actualice la página e inténtelo de nuevo.";
        case 413: return "El archivo es demasiado grande para enviarlo.";
        case 429: return "Se hicieron demasiadas solicitudes seguidas. Espere un momento e inténtelo de nuevo.";
        default: return status >= 500 ? "El servidor no pudo completar la solicitud. Inténtelo de nuevo en unos minutos." : porDefecto;
    }
}

export class ApiError extends Error {
    constructor(mensaje, { status, errores, minutosRestantes, codigo } = {}) {
        super(mensaje);
        this.status = status;
        this.errores = errores ?? [];
        this.minutosRestantes = minutosRestantes ?? null;
        this.codigo = codigo ?? null;
    }
}

let onSesionInvalida = null;

// Peticiones que llevan más de MS_LENTO sin respuesta. Mientras haya alguna se avisa que el servidor está iniciando.
const MS_LENTO = 6000;
let lentas = 0;
const avisarLento = () => window.dispatchEvent(new CustomEvent("sigra:servidor-lento", { detail: lentas > 0 }));

async function fetchVigilado(url, opciones) {
    let marcada = false;
    const temporizador = setTimeout(() => { marcada = true; lentas++; avisarLento(); }, MS_LENTO);
    try {
        return await fetch(url, opciones);
    } finally {
        clearTimeout(temporizador);
        if (marcada) { lentas--; avisarLento(); }
    }
}

export function setOnSesionInvalida(callback) {
    onSesionInvalida = callback;
}

export async function apiRequest(path, { method = "GET", body, auth = true, headers: extraHeaders } = {}) {
    const esFormulario = typeof FormData !== "undefined" && body instanceof FormData;
    const headers = { ...(esFormulario ? {} : { "Content-Type": "application/json" }), ...extraHeaders };
    if (auth) {
        const token = getToken();
        if (token) headers.Authorization = `Bearer ${token}`;
    }

    let response;
    try {
        response = await fetchVigilado(`${BASE_URL}${path}`, {
            method,
            headers,
            body: body === undefined ? undefined : esFormulario ? body : JSON.stringify(body),
        });
    } catch {
        throw new ApiError("No se pudo conectar con el servidor. Verifique su conexión.", { status: 0 });
    }

    const texto = await response.text();
    let data = null;
    if (texto) {
        try {
            data = JSON.parse(texto);
        } catch {
            data = null;
        }
    }

    if (response.status === 401 && auth) {
        clearToken();
        if (onSesionInvalida) onSesionInvalida(data?.mensaje);
    }

    if (!response.ok) {
        throw new ApiError(data?.mensaje ?? mensajePorEstado(response.status, "No se pudo completar la solicitud."), {
            status: response.status,
            errores: data?.errores,
            minutosRestantes: data?.minutosRestantes,
            codigo: data?.codigo,
        });
    }

    return data;
}

export async function apiDownload(path, { method = "GET", body } = {}) {
    const token = getToken();
    const headers = { ...(token ? { Authorization: `Bearer ${token}` } : {}), ...(body ? { "Content-Type": "application/json" } : {}) };
    let response;
    try { response = await fetch(`${BASE_URL}${path}`, { method, headers, body: body ? JSON.stringify(body) : undefined }); }
    catch { throw new ApiError("No se pudo conectar con el servidor.", { status: 0 }); }
    if (!response.ok) {
        const data = await response.json().catch(() => null);
        if (response.status === 401) { clearToken(); onSesionInvalida?.(data?.mensaje); }
        throw new ApiError(data?.mensaje ?? mensajePorEstado(response.status, "No se pudo generar el documento."), { status: response.status, errores: data?.errores, codigo: data?.codigo });
    }
    return response.blob();
}

// Descarga un archivo protegido (requiere el token) y devuelve el Blob para verlo o guardarlo.
export async function apiBlob(path) {
    const token = getToken();
    let response;
    try {
        response = await fetch(`${BASE_URL}${path}`, { headers: token ? { Authorization: `Bearer ${token}` } : {} });
    } catch {
        throw new ApiError("No se pudo conectar con el servidor. Verifique su conexión.", { status: 0 });
    }

    if (response.status === 401) {
        clearToken();
        if (onSesionInvalida) onSesionInvalida();
    }

    if (!response.ok) {
        const data = await response.json().catch(() => null);
        throw new ApiError(data?.mensaje ?? mensajePorEstado(response.status, "No se pudo obtener el archivo."), { status: response.status });
    }

    return response.blob();
}
