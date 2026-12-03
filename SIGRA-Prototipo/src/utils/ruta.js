import { useSyncExternalStore } from "react";

// Rutas del portal sobre la API de historial del navegador: /modulo y /tickets/{id}.
// Permiten compartir el enlace, usar Atrás y recargar sin volver al inicio.
const EVENTO = "sigra:ruta";

function suscribir(avisar) {
    window.addEventListener("popstate", avisar);
    window.addEventListener(EVENTO, avisar);
    return () => {
        window.removeEventListener("popstate", avisar);
        window.removeEventListener(EVENTO, avisar);
    };
}

export function useRuta() {
    const ruta = useSyncExternalStore(suscribir, () => window.location.pathname);
    return ruta.split("/").filter(Boolean);
}

export function irA(ruta) {
    if (ruta === window.location.pathname) return;
    window.history.pushState({}, "", ruta);
    window.dispatchEvent(new Event(EVENTO));
}
