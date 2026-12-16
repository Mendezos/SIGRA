const quitarTildes = (texto = "") =>
    texto.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();

import { hoyISO, tienePermiso } from "../inventario/helpers";
import { rolPermitido } from "../../utils/roles";

const tiene = (role, lista) => lista.includes(quitarTildes(role));

const ADMIN = "administrador del sistema";
const VENDEDOR = "vendedor / ejecutivo de cuenta";

// Cada función combina el rol que la historia permite con el permiso que el administrador dio a ese rol en el módulo.
const MODULO_FRECUENCIAS = 11;
const permitido = (user, roles, accion) => rolPermitido(user.role, roles) && tienePermiso(user, MODULO_FRECUENCIAS, accion);

export const puedeRegistrarSolicitud = (user) => permitido(user, [ADMIN, VENDEDOR], "escritura");
export const esVendedor = (role) => tiene(role, [VENDEDOR]);
export const esAdministrador = (role) => tiene(role, [ADMIN]);
export const puedeAtenderAlerta = (user) => permitido(user, [ADMIN, VENDEDOR], "escritura");
export const puedeVerResumenFrecuencias = (user) => permitido(user, [ADMIN, "gerente"], "lectura");

export const tamano = (bytes) =>
    bytes >= 1024 * 1024 ? `${(bytes / (1024 * 1024)).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;

// Tiempo que falta en años y meses de calendario (del 15/12/2026 al 12/12/2031 son 4 años y 11 meses, no "4 años").
export function aniosYMeses(desde, hasta) {
    const [a1, m1, d1] = desde.split("-").map(Number);
    const [a2, m2, d2] = hasta.split("-").map(Number);
    let meses = (a2 - a1) * 12 + (m2 - m1) - (d2 < d1 ? 1 : 0);
    const anios = Math.floor(meses / 12);
    meses %= 12;
    const partes = [];
    if (anios > 0) partes.push(`${anios} ${anios === 1 ? "año" : "años"}`);
    if (meses > 0) partes.push(`${meses} ${meses === 1 ? "mes" : "meses"}`);
    return partes.join(" y ") || "menos de un mes";
}

// Con más de 60 días se expresa en años y meses; con menos, en días. `vence` es una fecha (aaaa-mm-dd).
export const textoDias = (dias, vence) =>
    dias < 0 ? `Venció hace ${-dias} día(s)`
        : dias === 0 ? "Vence hoy"
            : dias > 60 && vence ? aniosYMeses(hoyISO(), String(vence).slice(0, 10))
                : `${dias} día(s)`;

export function extensionDe(nombre) {
    const i = nombre.lastIndexOf(".");
    return i < 0 ? "" : nombre.slice(i).toLowerCase();
}

export { fechaCorta, fechaHora, hoyISO } from "../inventario/helpers";
