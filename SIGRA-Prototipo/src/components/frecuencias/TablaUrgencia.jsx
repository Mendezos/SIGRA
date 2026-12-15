import { useState } from "react";
import StatusBadge from "../StatusBadge";
import { Button, Paginacion } from "../ui";
import { COLORS } from "../uiTheme";
import * as api from "../../services/frecuenciasService";
import { fechaCorta, hoyISO } from "./helpers";

// Primero lo más urgente: vencidas, por renovar y trámites en curso; al final lo que no requiere acción.
const ORDEN = { "Vencida": 0, "Por renovar": 1, "En renovación": 2, "En solicitud": 3, "Vigente": 4, "Renovada": 5, "Cancelada": 6 };
const FILTROS = ["", "Vencida", "Por renovar", "En renovación", "En solicitud", "Vigente"];

const dias = (vence) => Math.round((new Date(`${vence.slice(0, 10)}T00:00:00`) - new Date(`${hoyISO()}T00:00:00`)) / 86400000);

// Tiempo que falta en años y meses de calendario (del 15/12/2026 al 12/12/2031 son 4 años y 11 meses, no "4 años").
function aniosYMeses(desde, hasta) {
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

function tiempoRestante(s) {
    if (s.estado === "Vencida") return "Sin renovar";
    if (s.estado === "Renovada" || s.estado === "Cancelada") return "—";
    if (s.estado === "En solicitud" || !s.fechaVencimiento) return "En trámite";
    const d = dias(s.fechaVencimiento);
    if (d < 0) return `Venció hace ${-d} días`;
    if (d === 0) return "Vence hoy";
    if (d > 60) return `Faltan ${aniosYMeses(hoyISO(), s.fechaVencimiento.slice(0, 10))}`;
    return `Faltan ${d} ${d === 1 ? "día" : "días"}`;
}

export function FiltrosPorEstado({ todas, estado, onElegir }) {
    return (
        <div className="flex flex-wrap gap-2 mb-4" role="group" aria-label="Filtrar por estado">
            {FILTROS.map((e) => {
                const activo = estado === e;
                return (
                    <button key={e || "todas"} type="button" aria-pressed={activo} onClick={() => onElegir(e)} className="rounded-full px-3.5 py-2 text-xs"
                        style={{ border: `1px solid ${activo ? COLORS.greenDark : COLORS.border}`, backgroundColor: activo ? COLORS.greenDark : "#FFFFFF", color: activo ? "#FFFFFF" : COLORS.charcoal, fontWeight: 600 }}>
                        {e || "Todas"} ({e ? todas.filter((s) => s.estado === e).length : todas.length})
                    </button>
                );
            })}
        </div>
    );
}

export default function TablaUrgencia({ solicitudes, cargando, mensajeVacio, onVer }) {
    const [pagina, setPagina] = useState(1);
    const [tamano, setTamano] = useState(12);
    const ordenadas = [...solicitudes].sort((a, b) =>
        (ORDEN[a.estado] ?? 9) - (ORDEN[b.estado] ?? 9) || String(a.fechaVencimiento ?? "9999").localeCompare(String(b.fechaVencimiento ?? "9999")));
    const segura = Math.min(pagina, Math.max(1, Math.ceil(ordenadas.length / tamano)));
    const visibles = ordenadas.slice((segura - 1) * tamano, segura * tamano);

    return (
        <>
            {/* En el teléfono: una tarjeta por solicitud, sin desplazamiento lateral. */}
            <ul className="md:hidden flex flex-col gap-3">
                {visibles.length === 0 && <li className="rounded-xl px-4 py-8 text-center text-sm" style={{ border: `1px dashed ${COLORS.border}`, color: COLORS.muted }}>{cargando ? "Cargando..." : mensajeVacio}</li>}
                {visibles.map((s) => (
                    <li key={s.idSolicitud} className="rounded-xl bg-white p-4" style={{ border: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}>
                        <div className="flex items-start justify-between gap-3">
                            <div className="min-w-0">
                                <p className="text-xs" style={{ color: COLORS.muted }}>{api.codigoSolicitud(s.idSolicitud)}</p>
                                <p className="text-sm break-words" style={{ fontWeight: 600 }}>{s.empresa}</p>
                            </div>
                            <StatusBadge value={s.estado} />
                        </div>
                        <dl className="mt-2 grid grid-cols-[auto,1fr] gap-x-3 gap-y-1 text-sm">
                            <dt className="text-xs pt-0.5" style={{ color: COLORS.muted }}>Frecuencia</dt><dd>{api.textoFrecuencia(s.frecuencia)}{s.banda ? ` · banda ${s.banda}` : ""}</dd>
                            <dt className="text-xs pt-0.5" style={{ color: COLORS.muted }}>Repetidora</dt><dd className="break-words">{s.numeroSerie}</dd>
                            <dt className="text-xs pt-0.5" style={{ color: COLORS.muted }}>Vence</dt><dd>{s.fechaVencimiento ? fechaCorta(`${s.fechaVencimiento.slice(0, 10)}T00:00:00`) : "—"}</dd>
                            <dt className="text-xs pt-0.5" style={{ color: COLORS.muted }}>Tiempo</dt><dd style={{ fontWeight: 600 }}>{tiempoRestante(s)}</dd>
                        </dl>
                        <Button className="mt-3 w-full" onClick={() => onVer(s)} aria-label={`Ver detalle de ${api.codigoSolicitud(s.idSolicitud)}`}>Ver detalle</Button>
                    </li>
                ))}
            </ul>
            <div className="hidden md:block overflow-x-auto rounded-xl" style={{ border: `1px solid ${COLORS.border}` }}>
                <table className="w-full text-sm min-w-[760px]">
                    <caption className="sr-only">Solicitudes de frecuencia ordenadas por urgencia</caption>
                    <thead>
                        <tr className="text-left" style={{ backgroundColor: COLORS.greenTint, color: COLORS.charcoal }}>
                            {["Solicitud", "Cliente y repetidora", "Frecuencia", "Estado", "Vence", "Tiempo restante"].map((c) => <th key={c} scope="col" className="px-4 py-3 text-xs">{c}</th>)}
                            <th scope="col" className="px-4 py-3"><span className="sr-only">Acciones</span></th>
                        </tr>
                    </thead>
                    <tbody>
                        {visibles.length === 0 && <tr><td colSpan={7} className="px-4 py-6 text-center" style={{ color: COLORS.muted }}>{cargando ? "Cargando..." : mensajeVacio}</td></tr>}
                        {visibles.map((s) => (
                            <tr key={s.idSolicitud} style={{ borderTop: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}>
                                <td className="px-4 py-3 whitespace-nowrap" style={{ fontWeight: 600 }}>{api.codigoSolicitud(s.idSolicitud)}</td>
                                <td className="px-4 py-3">{s.empresa}<span className="block text-xs" style={{ color: COLORS.muted }}>Repetidora {s.numeroSerie} · {s.vendedor}</span></td>
                                <td className="px-4 py-3 whitespace-nowrap">{api.textoFrecuencia(s.frecuencia)}{s.banda && <span className="block text-xs" style={{ color: COLORS.muted }}>Banda {s.banda}</span>}</td>
                                <td className="px-4 py-3"><StatusBadge value={s.estado} /></td>
                                <td className="px-4 py-3 whitespace-nowrap">{s.fechaVencimiento ? fechaCorta(`${s.fechaVencimiento.slice(0, 10)}T00:00:00`) : "—"}</td>
                                <td className="px-4 py-3 whitespace-nowrap" style={{ fontWeight: 600 }}>{tiempoRestante(s)}</td>
                                <td className="px-4 py-3 text-right"><Button className="whitespace-nowrap" onClick={() => onVer(s)} aria-label={`Ver detalle de ${api.codigoSolicitud(s.idSolicitud)}`}>Ver detalle</Button></td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            {ordenadas.length > 0 && <Paginacion total={ordenadas.length} page={segura} pageSize={tamano} sizes={[12, 24, 48]} itemLabel="solicitudes" onPageChange={setPagina} onPageSizeChange={(n) => { setTamano(n); setPagina(1); }} />}
            <p className="text-xs mt-2" style={{ color: COLORS.muted }}>Las solicitudes más urgentes aparecen primero: vencidas, por renovar y en trámite.</p>
        </>
    );
}
