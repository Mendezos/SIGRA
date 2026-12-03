import { useCallback, useEffect, useState } from "react";
import { History, Search } from "lucide-react";
import Modal from "../Modal";
import { Button, DetailGrid, FieldLabel, Notice, Paginacion, Pill } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { ApiError } from "../../services/apiClient";
import * as api from "../../services/aiaService";
import { NOMBRE_RESULTADO, ORIGENES, RESULTADOS, TIPOS_ACCION, TONO_RESULTADO, fechaHoraAia, guion, nombreOrigen, nombreTipoAccion } from "./helpers";

function DetalleEvento({ id, onClose }) {
    const [ev, setEv] = useState(null);
    const [error, setError] = useState("");

    useEffect(() => {
        let activo = true;
        api.obtenerEventoAia(id)
            .then((d) => activo && setEv(d))
            .catch((e) => activo && setError(e instanceof ApiError ? e.message : "No se pudo cargar el detalle del evento."));
        return () => {
            activo = false;
        };
    }, [id]);

    return (
        <Modal open onClose={onClose} icon={History} title={ev ? `Evento ${ev.idAccion}` : "Detalle del evento"} subtitle={ev ? `${nombreTipoAccion(ev.tipoAccion)} · ${nombreOrigen(ev.origen)}` : ""} width="max-w-2xl"
            footer={<div className="flex justify-end"><Button variant="primary" onClick={onClose}>Cerrar</Button></div>}>
            {error && <Notice tone="error">{error}</Notice>}
            {!ev && !error && <p className="text-sm" style={{ color: COLORS.muted }}>Cargando detalle...</p>}
            {ev && (
                <DetailGrid
                    items={[
                        { label: "Fecha y hora", value: fechaHoraAia(ev.fecha) },
                        { label: "Quién", value: ev.usuario ?? "Proceso automático" },
                        { label: "Módulo", value: guion(ev.modulo) },
                        { label: "Origen", value: nombreOrigen(ev.origen) },
                        { label: "Tipo de acción", value: nombreTipoAccion(ev.tipoAccion) },
                        { label: "Resultado", value: NOMBRE_RESULTADO[ev.resultado] ?? ev.resultado },
                        { label: "Confianza", value: ev.confianza != null ? `${Math.round(ev.confianza)}%` : "—" },
                        { label: "Requiere aprobación", value: ev.requiereAprobacion ? "Sí" : "No" },
                        { label: "Regla aplicada", value: ev.codigoRegla ? `${ev.nombreRegla ?? ev.codigoRegla} (versión ${ev.versionRegla ?? "—"})` : "—" },
                        { label: "Escalado a", value: guion(ev.responsableEscalamiento) },
                        { label: "Pregunta o entrada", value: guion(ev.pregunta), wide: true },
                        { label: "Respuesta", value: guion(ev.respuesta), wide: true },
                        { label: "Motivo", value: guion(ev.motivo), wide: true },
                        ...(ev.datosJson ? [{ label: "Datos registrados", value: ev.datosJson, wide: true }] : []),
                    ]}
                />
            )}
        </Modal>
    );
}

// AIA-010: todo lo que hizo el agente (y las personas sobre él), con filtros y detalle.
export default function HistorialAiaTab() {
    const [filtros, setFiltros] = useState(api.FILTROS_HISTORIAL_VACIOS);
    const [aplicados, setAplicados] = useState(api.FILTROS_HISTORIAL_VACIOS);
    const [pagina, setPagina] = useState(1);
    const [tamano, setTamano] = useState(10);
    const [datos, setDatos] = useState(null);
    const [cargando, setCargando] = useState(false);
    const [error, setError] = useState("");
    const [detalle, setDetalle] = useState(null);

    const rangoInvalido = Boolean(filtros.desde && filtros.hasta && filtros.desde > filtros.hasta);
    const confianzaInvalida = filtros.confianzaMin !== "" && filtros.confianzaMax !== "" && Number(filtros.confianzaMin) > Number(filtros.confianzaMax);
    const set = (campo) => (e) => setFiltros({ ...filtros, [campo]: e.target.value });

    const cargar = useCallback(async () => {
        setCargando(true);
        try {
            setDatos(await api.consultarHistorialAia(aplicados, pagina, tamano));
            setError("");
        } catch (e) {
            setDatos(null);
            setError(e instanceof ApiError ? e.message : "No se pudo consultar el historial del agente.");
        } finally {
            setCargando(false);
        }
    }, [aplicados, pagina, tamano]);

    useEffect(() => {
        let activo = true;
        Promise.resolve().then(() => activo && cargar());
        return () => {
            activo = false;
        };
    }, [cargar]);

    function buscar() {
        if (rangoInvalido || confianzaInvalida) return;
        setPagina(1);
        setAplicados(filtros);
    }

    function limpiar() {
        setFiltros(api.FILTROS_HISTORIAL_VACIOS);
        setAplicados(api.FILTROS_HISTORIAL_VACIOS);
        setPagina(1);
    }

    const hayFiltros = Object.values(aplicados).some(Boolean);

    return (
        <div>
            <p className="text-sm mb-4" style={{ color: COLORS.muted }}>Consultas, avisos, sugerencias, cambios de prioridad y de reglas, y los accesos denegados. Cada fila indica quién, cuándo, con qué regla y con qué resultado.</p>

            <div className="rounded-lg border p-4 mb-5" style={{ borderColor: COLORS.border }}>
                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                    <FieldLabel label="Tipo de acción">
                        <select value={filtros.tipoAccion} onChange={set("tipoAccion")} className={inputClass} style={inputStyle}>
                            <option value="">Todas</option>
                            {TIPOS_ACCION.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
                        </select>
                    </FieldLabel>
                    <FieldLabel label="Origen">
                        <select value={filtros.origen} onChange={set("origen")} className={inputClass} style={inputStyle}>
                            <option value="">Todos</option>
                            {ORIGENES.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
                        </select>
                    </FieldLabel>
                    <FieldLabel label="Resultado">
                        <select value={filtros.resultado} onChange={set("resultado")} className={inputClass} style={inputStyle}>
                            <option value="">Todos</option>
                            {RESULTADOS.map((r) => <option key={r.value} value={r.value}>{r.label}</option>)}
                        </select>
                    </FieldLabel>
                    <FieldLabel label="Módulo">
                        <input type="text" value={filtros.modulo} onChange={set("modulo")} className={inputClass} style={inputStyle} placeholder="Ej. Tickets" />
                    </FieldLabel>
                    <FieldLabel label="Confianza mínima (%)">
                        <input type="number" min="0" max="100" value={filtros.confianzaMin} onChange={set("confianzaMin")} className={inputClass} style={inputStyle} />
                    </FieldLabel>
                    <FieldLabel label="Confianza máxima (%)">
                        <input type="number" min="0" max="100" value={filtros.confianzaMax} onChange={set("confianzaMax")} className={inputClass} style={inputStyle} />
                    </FieldLabel>
                    <FieldLabel label="Desde">
                        <input type="date" value={filtros.desde} onChange={set("desde")} aria-invalid={rangoInvalido || undefined} className={inputClass} style={inputStyle} />
                    </FieldLabel>
                    <FieldLabel label="Hasta">
                        <input type="date" value={filtros.hasta} onChange={set("hasta")} aria-invalid={rangoInvalido || undefined} className={inputClass} style={inputStyle} />
                    </FieldLabel>
                </div>
                <div className="flex gap-2 mt-4">
                    <Button variant="primary" onClick={buscar} disabled={rangoInvalido || confianzaInvalida}><Search size={14} className="inline mr-2" />Buscar</Button>
                    <Button onClick={limpiar} disabled={!hayFiltros && !Object.values(filtros).some(Boolean)}>Limpiar</Button>
                </div>
                {rangoInvalido && <p className="mt-3 text-sm" style={{ color: COLORS.red }}>La fecha inicial no puede ser posterior a la final. Corrija el rango de fechas.</p>}
                {confianzaInvalida && <p className="mt-3 text-sm" style={{ color: COLORS.red }}>La confianza mínima no puede ser mayor que la máxima.</p>}
            </div>

            {error && <Notice tone="error">{error}</Notice>}
            {datos && datos.items.length === 0 && !error && (
                <p className="text-sm py-8 text-center" style={{ color: COLORS.muted }}>
                    {hayFiltros ? "No hay eventos dentro de los filtros aplicados." : "Todavía no hay actividad registrada del agente."}
                </p>
            )}

            {datos && datos.items.length > 0 && (
                <>
                    <div className="overflow-x-auto rounded-lg border" style={{ borderColor: COLORS.border }}>
                        <table className="w-full text-sm">
                            <thead>
                                <tr className="text-left" style={{ background: "#F6F6F6", color: COLORS.muted }}>
                                    {["Fecha y hora", "Quién", "Acción", "Origen", "Detalle", "Confianza", "Resultado", ""].map((t) => <th key={t} className="px-3 py-2 font-medium whitespace-nowrap">{t}</th>)}
                                </tr>
                            </thead>
                            <tbody>
                                {datos.items.map((e) => (
                                    <tr key={e.idAccion} className="border-t align-top" style={{ borderColor: COLORS.border }}>
                                        <td className="px-3 py-2 whitespace-nowrap">{fechaHoraAia(e.fecha)}</td>
                                        <td className="px-3 py-2 whitespace-nowrap">{e.usuario ?? "Automático"}</td>
                                        <td className="px-3 py-2"><Pill tone="neutral">{nombreTipoAccion(e.tipoAccion)}</Pill></td>
                                        <td className="px-3 py-2 whitespace-nowrap">{nombreOrigen(e.origen)}</td>
                                        <td className="px-3 py-2 max-w-sm"><span className="line-clamp-2 break-words">{guion(e.pregunta ?? e.respuestaResumen ?? e.motivo)}</span></td>
                                        <td className="px-3 py-2 whitespace-nowrap">{e.confianza != null ? `${Math.round(e.confianza)}%` : "—"}</td>
                                        <td className="px-3 py-2"><Pill tone={TONO_RESULTADO[e.resultado] ?? "neutral"}>{NOMBRE_RESULTADO[e.resultado] ?? e.resultado}</Pill></td>
                                        <td className="px-3 py-2"><Button onClick={() => setDetalle(e.idAccion)}>Ver detalle</Button></td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                    <Paginacion total={datos.total} page={datos.pagina} pageSize={tamano} onPageChange={setPagina} onPageSizeChange={(n) => { setTamano(n); setPagina(1); }}
                        sizes={[10, 25, 50]} loading={cargando} itemLabel="eventos" />
                </>
            )}

            {detalle && <DetalleEvento id={detalle} onClose={() => setDetalle(null)} />}
        </div>
    );
}
