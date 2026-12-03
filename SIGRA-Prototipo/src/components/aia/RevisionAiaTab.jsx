import { useCallback, useEffect, useState } from "react";
import { ClipboardCheck } from "lucide-react";
import Modal from "../Modal";
import { Button, FieldLabel, Notice, Paginacion, Pill } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { ApiError } from "../../services/apiClient";
import * as api from "../../services/aiaService";
import { TONO_ESTADO, fechaHoraAia, guion, nombreTipoAviso } from "./helpers";

const FILTROS = [
    { value: "", label: "Por revisar" },
    { value: "Aprobada", label: "Aprobadas" },
    { value: "Rechazada", label: "Rechazadas" },
];

function ModalRevision({ item, aprobar, onClose, onHecho }) {
    const [correccion, setCorreccion] = useState("");
    const [observacion, setObservacion] = useState("");
    const [error, setError] = useState("");
    const [guardando, setGuardando] = useState(false);

    async function enviar(e) {
        e.preventDefault();
        if (!aprobar && !correccion.trim() && !observacion.trim()) return setError("Explique el motivo del rechazo o escriba la corrección.");
        setGuardando(true);
        try {
            await api.revisarSugerenciaAia(item.idSugerencia, { aprobar, correccion: correccion.trim() || null, observacion: observacion.trim() || null });
            onHecho(aprobar ? "La sugerencia quedó aprobada." : "La sugerencia quedó rechazada y se guardó la corrección.");
        } catch (err) {
            setError(err instanceof ApiError ? err.message : "No se pudo guardar la revisión.");
            setGuardando(false);
        }
    }

    return (
        <Modal open onClose={onClose} icon={ClipboardCheck} title={aprobar ? "Aprobar sugerencia" : "Rechazar o corregir sugerencia"} subtitle={item.titulo} width="max-w-lg"
            footer={<div className="flex justify-end gap-2"><Button onClick={onClose}>Cancelar</Button><Button variant="primary" type="submit" form="form-revision-aia" disabled={guardando}>{guardando ? "Guardando..." : aprobar ? "Aprobar" : "Guardar rechazo"}</Button></div>}>
            <form id="form-revision-aia" onSubmit={enviar} noValidate className="space-y-4">
                <p className="text-sm" style={{ color: COLORS.muted }}>{item.sugerencia}</p>
                {!aprobar && (
                    <FieldLabel label="Corrección (qué debió responder o sugerir)">
                        <textarea value={correccion} onChange={(e) => { setCorreccion(e.target.value); setError(""); }} rows={3} maxLength={1000} className={inputClass} style={inputStyle} />
                    </FieldLabel>
                )}
                <FieldLabel label={aprobar ? "Observación (opcional)" : "Motivo del rechazo"}>
                    <textarea value={observacion} onChange={(e) => { setObservacion(e.target.value); setError(""); }} rows={2} maxLength={500} className={inputClass} style={inputStyle} />
                </FieldLabel>
                {error && <p role="alert" className="text-sm" style={{ color: COLORS.red }}>{error}</p>}
            </form>
        </Modal>
    );
}

// AIA-009: el administrador revisa lo que el agente sugirió con poca confianza o sin respaldo suficiente.
export default function RevisionAiaTab({ onChanged }) {
    const [filtro, setFiltro] = useState("");
    const [pagina, setPagina] = useState(1);
    const [tamano, setTamano] = useState(10);
    const [datos, setDatos] = useState(null);
    const [revisando, setRevisando] = useState(null);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");
    const [cargando, setCargando] = useState(false);

    const cargar = useCallback(async () => {
        setCargando(true);
        try {
            setDatos(await api.listarRevisionAia(filtro, pagina, tamano));
            setError("");
        } catch (e) {
            setDatos(null);
            setError(e instanceof ApiError ? e.message : "No se pudo cargar la cola de revisión.");
        } finally {
            setCargando(false);
        }
    }, [filtro, pagina, tamano]);

    useEffect(() => {
        let activo = true;
        Promise.resolve().then(() => activo && cargar());
        return () => {
            activo = false;
        };
    }, [cargar]);

    function terminado(texto) {
        setRevisando(null);
        setMensaje(texto);
        cargar();
        onChanged?.();
    }

    const items = datos?.items ?? [];

    return (
        <div>
            <p className="text-sm mb-4" style={{ color: COLORS.muted }}>Sugerencias y respuestas del agente que necesitan la mirada de una persona. Lo que apruebe o corrija queda en el historial.</p>
            <div className="flex flex-wrap items-center gap-2 mb-4">
                {FILTROS.map((f) => (
                    <button key={f.value} type="button" aria-pressed={filtro === f.value} onClick={() => { setFiltro(f.value); setPagina(1); setMensaje(""); }}
                        className="px-3.5 py-1.5 rounded-full text-xs" style={{ border: `1px solid ${COLORS.border}`, backgroundColor: filtro === f.value ? COLORS.greenTint : "transparent", color: filtro === f.value ? COLORS.greenDark : COLORS.muted, fontWeight: filtro === f.value ? 600 : 400 }}>
                        {f.label}
                    </button>
                ))}
            </div>

            {error && <Notice tone="error">{error}</Notice>}
            {mensaje && <Notice tone="success">{mensaje}</Notice>}
            {!datos && !error && <p className="text-sm py-6 text-center" style={{ color: COLORS.muted }}>Cargando...</p>}
            {datos && items.length === 0 && (
                <p className="text-sm py-6 text-center" style={{ color: COLORS.muted }}>
                    {filtro ? "No hay sugerencias en este estado." : "No hay sugerencias por revisar. Aquí aparecerán las del agente que queden por debajo de la confianza configurada."}
                </p>
            )}

            {items.length > 0 && (
                <ul className="space-y-3">
                    {items.map((s) => (
                        <li key={s.idSugerencia} className="rounded-xl px-4 py-3 bg-white" style={{ border: `1px solid ${COLORS.border}` }}>
                            <div className="flex flex-wrap items-start gap-3">
                                <div className="flex-1 min-w-[16rem]">
                                    <p className="text-sm" style={{ color: COLORS.charcoal, fontWeight: 600 }}>{s.titulo}</p>
                                    {s.entrada && <p className="text-xs mt-0.5" style={{ color: COLORS.muted }}>Entrada: {s.entrada}</p>}
                                    <p className="text-xs mt-0.5" style={{ color: COLORS.charcoal }}>Sugerencia: {guion(s.sugerencia)}</p>
                                    <p className="text-[11px] mt-1" style={{ color: COLORS.muted }}>
                                        {nombreTipoAviso(s.tipo)} · {fechaHoraAia(s.fechaCreacion)}{s.confianza != null ? ` · Confianza ${Math.round(s.confianza)}%` : ""}
                                    </p>
                                    {s.revisionEstado !== "SinRevisar" && (
                                        <p className="text-xs mt-2" style={{ color: COLORS.charcoal }}>
                                            <span style={{ fontWeight: 600 }}>{s.revisionEstado === "Aprobada" ? "Aprobada" : "Rechazada"}</span>
                                            {` · ${fechaHoraAia(s.fechaRevision)}`}
                                            {s.revisionCorreccion && <span className="block" style={{ color: COLORS.muted }}>Corrección: {s.revisionCorreccion}</span>}
                                            {s.revisionObservacion && <span className="block" style={{ color: COLORS.muted }}>{s.revisionObservacion}</span>}
                                        </p>
                                    )}
                                </div>
                                <Pill tone={TONO_ESTADO[s.estado] ?? "neutral"}>{s.estado}</Pill>
                            </div>
                            {s.revisionEstado === "SinRevisar" && (
                                <div className="flex gap-2 mt-3">
                                    <Button variant="primary" onClick={() => { setRevisando({ item: s, aprobar: true }); setMensaje(""); }}>Aprobar</Button>
                                    <Button onClick={() => { setRevisando({ item: s, aprobar: false }); setMensaje(""); }}>Rechazar o corregir</Button>
                                </div>
                            )}
                        </li>
                    ))}
                </ul>
            )}

            {datos && datos.total > 0 && (
                <Paginacion total={datos.total} page={datos.pagina} pageSize={tamano} onPageChange={setPagina} onPageSizeChange={(n) => { setTamano(n); setPagina(1); }}
                    sizes={[5, 10, 25]} loading={cargando} itemLabel="sugerencias" />
            )}

            {revisando && <ModalRevision item={revisando.item} aprobar={revisando.aprobar} onClose={() => setRevisando(null)} onHecho={terminado} />}
        </div>
    );
}
