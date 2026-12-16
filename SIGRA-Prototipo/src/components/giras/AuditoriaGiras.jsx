import { useState } from "react";
import { Button, FieldLabel, Notice } from "../ui";
import { exportarAuditoriaGiras, listarAuditoriaGiras } from "../../services/girasService";
import { formatearFechaAgenda } from "../../utils/format";

import { COLORS, inputClass, inputStyle } from "../uiTheme";

export default function AuditoriaGiras() {
    const [filtros, setFiltros] = useState({ idGira: "", idUsuario: "", desde: "", hasta: "" });
    const [eventos, setEventos] = useState([]);
    const [error, setError] = useState("");
    const [consultado, setConsultado] = useState(false);
    const [ocupado, setOcupado] = useState(false);
    async function consultar(event) {
        event.preventDefault();
        setOcupado(true);
        setError("");
        try {
            setEventos(await listarAuditoriaGiras(filtros));
            setConsultado(true);
        } catch (e) { setError(e.message); }
        finally { setOcupado(false); }
    }
    async function exportar(formato) {
        setOcupado(true);
        setError("");
        try {
            const archivo = await exportarAuditoriaGiras(filtros, formato);
            const url = URL.createObjectURL(archivo);
            const enlace = document.createElement("a");
            enlace.href = url;
            enlace.download = `auditoria-giras.${formato === "excel" ? "xlsx" : "pdf"}`;
            enlace.click();
            URL.revokeObjectURL(url);
        } catch (e) { setError(e.message); }
        finally { setOcupado(false); }
    }
    return <section className="mt-5">
        <h2 className="text-lg font-semibold">Bitácora de giras</h2>
        {error && <Notice tone="error">{error}</Notice>}
        <form onSubmit={consultar} className="grid grid-cols-1 md:grid-cols-4 gap-3 mt-3">
            {[["idGira", "Número de gira", "number"], ["idUsuario", "Número de usuario", "number"], ["desde", "Desde", "date"], ["hasta", "Hasta", "date"]].map(([campo, etiqueta, tipo]) =>
                <FieldLabel key={campo} label={etiqueta}><input className={inputClass} style={inputStyle} type={tipo} min={tipo === "number" ? "1" : undefined} value={filtros[campo]} onChange={e => setFiltros(v => ({ ...v, [campo]: e.target.value }))} /></FieldLabel>)}
            <div className="flex gap-2 md:col-span-4">
                <Button type="submit" variant="primary" disabled={ocupado}>Consultar</Button>
                <Button disabled={ocupado} onClick={() => exportar("excel")}>Excel</Button>
                <Button disabled={ocupado} onClick={() => exportar("pdf")}>PDF</Button>
            </div>
        </form>
        {consultado && eventos.length === 0 && <p className="mt-3">No hay eventos para los filtros seleccionados.</p>}
        {eventos.map(evento => <DetalleEvento key={evento.idAuditoria} evento={evento} />)}
    </section>;
}

function DetalleEvento({ evento }) {
    // El servidor ya entrega el texto traducido (nombres, placas, empresas); aquí solo se muestra.
    const lineas = evento.lineas ?? [];
    const cambios = lineas.filter(l => l.antes != null);
    const datos = lineas.filter(l => l.antes == null);
    return <article className="mt-3 rounded-xl border bg-white p-4" style={{ borderColor: COLORS.border }}>
        <p className="font-medium">{evento.idGira == null ? "Configuración general" : evento.codigoGira} · {evento.accionTexto || evento.accion}</p>
        <p className="text-sm">{evento.usuario} · {formatearFechaAgenda(evento.fecha)} (hora de Costa Rica)</p>
        {datos.length > 0 && <dl className="grid grid-cols-1 md:grid-cols-2 gap-x-6 gap-y-1 text-sm mt-3">
            {datos.map(({ etiqueta, valor }, i) => <div key={`${etiqueta}-${i}`} className="flex gap-2">
                <dt className="font-medium shrink-0">{etiqueta}:</dt>
                <dd className="break-words">{valor}</dd>
            </div>)}
        </dl>}
        {cambios.length > 0 && <div className="mt-3 text-sm">
            <p className="font-medium">Qué cambió</p>
            <ul className="mt-1 space-y-1">
                {cambios.map(({ etiqueta, antes, valor }, i) => <li key={`${etiqueta}-${i}`}>
                    <span className="font-medium">{etiqueta}:</span> {antes} <span aria-hidden="true">→</span><span className="sr-only"> cambió a </span> {valor}
                </li>)}
            </ul>
        </div>}
    </article>;
}
