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

function tiempoRestante(s) {
    if (s.estado === "Vencida") return "Sin renovar";
    if (s.estado === "Renovada" || s.estado === "Cancelada") return "—";
    if (s.estado === "En solicitud" || !s.fechaVencimiento) return "En trámite";
    const d = dias(s.fechaVencimiento);
    if (d < 0) return `Venció hace ${-d} días`;
    if (d === 0) return "Vence hoy";
    if (d > 365) { const anios = Math.floor(d / 365); return `${anios} ${anios === 1 ? "año" : "años"}`; }
    return `${d} ${d === 1 ? "día" : "días"}`;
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
            <div className="overflow-x-auto rounded-xl" style={{ border: `1px solid ${COLORS.border}` }}>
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
                                <td className="px-4 py-3 whitespace-nowrap">{s.frecuencia ? `${s.frecuencia} ${s.banda ?? ""}` : "—"}</td>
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
