import { useCallback, useEffect, useState } from "react";
import { CheckCircle2, ChevronDown, ChevronUp, Sparkles } from "lucide-react";
import Modal from "../Modal";
import { Button, FieldLabel, Notice, Paginacion, Pill } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { ApiError } from "../../services/apiClient";
import * as api from "../../services/aiaService";
import { DECISIONES_FALLA, TONO_ESTADO, fechaDia, fechaHoraAia, guion, leerPayload, nombreDecision, nombreTipoAviso } from "./helpers";

const ESTADOS = [
    { value: "Pendiente", label: "Pendientes" },
    { value: "Atendida", label: "Atendidos" },
    { value: "Rechazada", label: "Descartados" },
];

// Boletas que originaron el aviso (vienen dentro del detalle que guardó el agente).
function DetalleAviso({ aviso }) {
    const datos = leerPayload(aviso.payloadJson);
    const boletas = Array.isArray(datos?.boletas) ? datos.boletas : [];
    const porTipo = Array.isArray(datos?.porTipo) ? datos.porTipo : [];
    return (
        <div className="mt-3 rounded-lg px-3 py-3 text-xs space-y-2" style={{ backgroundColor: "#F6FAF5", border: `1px solid ${COLORS.border}` }}>
            {aviso.entrada && <p style={{ color: COLORS.muted }}>{aviso.entrada}</p>}
            {porTipo.length > 0 && (
                <p style={{ color: COLORS.charcoal }}>
                    <span style={{ fontWeight: 600 }}>Por tipo de servicio: </span>
                    {porTipo.map((t) => `${t.tipoServicio} (${t.cantidad})`).join(", ")}
                </p>
            )}
            {boletas.length > 0 ? (
                <ul className="space-y-1">
                    {boletas.map((b) => (
                        <li key={b.idTicket} style={{ color: COLORS.charcoal }}>
                            <span style={{ fontWeight: 600 }}>{b.numeroBoleta ? `Boleta ${b.numeroBoleta}` : `Boleta #${b.idTicket}`}</span>
                            <span style={{ color: COLORS.muted }}> · {fechaDia(b.fecha)} · {b.tipoServicio} · {b.estado}</span>
                            {b.problema && <span className="block" style={{ color: COLORS.muted }}>{b.problema}</span>}
                        </li>
                    ))}
                </ul>
            ) : (
                <p style={{ color: COLORS.muted }}>Este aviso no trae el detalle de las boletas.</p>
            )}
        </div>
    );
}

function ModalResolver({ aviso, modo, onClose, onHecho }) {
    const esFalla = aviso.tipo === "FallaRepetida";
    const descartar = modo === "descartar";
    const [decision, setDecision] = useState("");
    const [motivo, setMotivo] = useState("");
    const [error, setError] = useState("");
    const [guardando, setGuardando] = useState(false);

    async function enviar(e) {
        e.preventDefault();
        if (descartar && !motivo.trim()) return setError("Escriba el motivo por el que descarta el aviso.");
        if (!descartar && esFalla && !decision) return setError("Elija qué se decide con el equipo.");
        setGuardando(true);
        try {
            await api.decidirAvisoAia(aviso.idSugerencia, {
                estado: descartar ? "Rechazada" : "Atendida",
                decision: !descartar && esFalla ? decision : null,
                motivo: motivo.trim() || null,
            });
            onHecho(descartar ? "El aviso se descartó." : "El aviso quedó atendido.");
        } catch (err) {
            setError(err instanceof ApiError ? err.message : "No se pudo guardar la decisión.");
            setGuardando(false);
        }
    }

    return (
        <Modal open onClose={onClose} icon={CheckCircle2} title={descartar ? "Descartar aviso" : "Atender aviso"} subtitle={aviso.titulo} width="max-w-lg"
            footer={<div className="flex justify-end gap-2"><Button onClick={onClose}>Cancelar</Button><Button variant="primary" type="submit" form="form-aviso-aia" disabled={guardando}>{guardando ? "Guardando..." : descartar ? "Descartar aviso" : "Guardar decisión"}</Button></div>}>
            <form id="form-aviso-aia" onSubmit={enviar} noValidate className="space-y-4">
                <p className="text-sm" style={{ color: COLORS.muted }}>{aviso.sugerencia}</p>
                {!descartar && esFalla && (
                    <fieldset>
                        <legend className="text-xs mb-2" style={{ color: COLORS.muted, fontWeight: 600 }}>¿Qué se decide con el equipo? *</legend>
                        <div className="space-y-2">
                            {DECISIONES_FALLA.map((d) => (
                                <label key={d.value} className="flex items-center gap-2 text-sm cursor-pointer" style={{ color: COLORS.charcoal }}>
                                    <input type="radio" name="decision" value={d.value} checked={decision === d.value} onChange={() => { setDecision(d.value); setError(""); }} />
                                    {d.label}
                                </label>
                            ))}
                        </div>
                    </fieldset>
                )}
                <FieldLabel label={descartar ? "Motivo *" : "Nota (opcional)"}>
                    <textarea value={motivo} onChange={(e) => { setMotivo(e.target.value); setError(""); }} rows={3} maxLength={500} className={inputClass} style={inputStyle}
                        placeholder={descartar ? "Por qué no corresponde actuar" : "Qué se hizo o se va a hacer"} />
                </FieldLabel>
                {error && <p role="alert" className="text-sm" style={{ color: COLORS.red }}>{error}</p>}
            </form>
        </Modal>
    );
}

// Avisos que el agente crea por reglas (fallas repetidas, clientes con muchos reportes). Cada rol ve solo los de los módulos que
// puede consultar; resolverlos exige además permiso de edición sobre ese módulo (lo valida el servidor).
export default function AvisosAiaPanel({ compacto = false, onChanged }) {
    const [estado, setEstado] = useState("Pendiente");
    const [pagina, setPagina] = useState(1);
    const [tamano, setTamano] = useState(10);
    const [datos, setDatos] = useState(null);
    const [abierto, setAbierto] = useState(null);
    const [resolviendo, setResolviendo] = useState(null);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");
    const [cargando, setCargando] = useState(false);

    const cargar = useCallback(async () => {
        setCargando(true);
        try {
            setDatos(await api.listarAvisosAia(estado, pagina, tamano));
            setError("");
        } catch (e) {
            setDatos(null);
            setError(e instanceof ApiError ? e.message : "No se pudieron cargar los avisos del agente.");
        } finally {
            setCargando(false);
        }
    }, [estado, pagina, tamano]);

    useEffect(() => {
        let activo = true;
        Promise.resolve().then(() => activo && cargar());
        return () => {
            activo = false;
        };
    }, [cargar]);

    function terminado(texto) {
        setResolviendo(null);
        setMensaje(texto);
        cargar();
        onChanged?.();
    }

    const items = datos?.items ?? [];

    return (
        <div>
            {!compacto && <p className="text-sm mb-4" style={{ color: COLORS.muted }}>Avisos que el agente genera cuando una regla se cumple. No cambian ningún dato: solo informan y piden una decisión.</p>}
            <div className="flex flex-wrap items-center gap-2 mb-4">
                {ESTADOS.map((e) => (
                    <button key={e.value} type="button" aria-pressed={estado === e.value} onClick={() => { setEstado(e.value); setPagina(1); setMensaje(""); }}
                        className="px-3.5 py-1.5 rounded-full text-xs" style={{ border: `1px solid ${COLORS.border}`, backgroundColor: estado === e.value ? COLORS.greenTint : "transparent", color: estado === e.value ? COLORS.greenDark : COLORS.muted, fontWeight: estado === e.value ? 600 : 400 }}>
                        {e.label}
                    </button>
                ))}
            </div>

            {error && <Notice tone="error">{error}</Notice>}
            {mensaje && <Notice tone="success">{mensaje}</Notice>}
            {!datos && !error && <p className="text-sm py-6 text-center" style={{ color: COLORS.muted }}>Cargando avisos...</p>}
            {datos && items.length === 0 && (
                <p className="text-sm py-6 text-center" style={{ color: COLORS.muted }}>
                    {estado === "Pendiente" ? "No hay avisos pendientes del agente." : "No hay avisos en este estado."}
                </p>
            )}

            {items.length > 0 && (
                <ul className="space-y-3">
                    {items.map((a) => (
                        <li key={a.idSugerencia} className="rounded-xl px-4 py-3 bg-white" style={{ border: `1px solid ${COLORS.border}` }}>
                            <div className="flex flex-wrap items-start gap-3">
                                <span className="flex items-center justify-center w-9 h-9 rounded-xl shrink-0" style={{ backgroundColor: COLORS.greenTint, color: COLORS.green }}><Sparkles size={17} /></span>
                                <div className="flex-1 min-w-[16rem]">
                                    <p className="text-sm" style={{ color: COLORS.charcoal, fontWeight: 600 }}>{a.titulo}</p>
                                    <p className="text-xs mt-0.5" style={{ color: COLORS.muted }}>{a.sugerencia}</p>
                                    <p className="text-[11px] mt-1" style={{ color: COLORS.muted }}>
                                        {nombreTipoAviso(a.tipo)} · {fechaHoraAia(a.fechaCreacion)}{a.usuarioDestino ? ` · Para ${a.usuarioDestino}` : ""}
                                    </p>
                                    {a.estado !== "Pendiente" && (
                                        <p className="text-xs mt-2" style={{ color: COLORS.charcoal }}>
                                            <span style={{ fontWeight: 600 }}>{a.decision ? nombreDecision(a.decision) : a.estado === "Atendida" ? "Atendido" : "Descartado"}</span>
                                            {` · ${guion(a.usuarioDecision)} · ${fechaHoraAia(a.fechaDecision)}`}
                                            {a.motivoDecision && <span className="block" style={{ color: COLORS.muted }}>{a.motivoDecision}</span>}
                                        </p>
                                    )}
                                </div>
                                <Pill tone={TONO_ESTADO[a.estado] ?? "neutral"}>{a.estado === "Rechazada" ? "Descartado" : a.estado === "Atendida" ? "Atendido" : a.estado}</Pill>
                            </div>
                            <div className="flex flex-wrap items-center gap-2 mt-3">
                                <Button onClick={() => setAbierto(abierto === a.idSugerencia ? null : a.idSugerencia)}>
                                    {abierto === a.idSugerencia ? <ChevronUp size={14} className="inline mr-1.5" /> : <ChevronDown size={14} className="inline mr-1.5" />}Ver detalle
                                </Button>
                                {a.estado === "Pendiente" && (
                                    <>
                                        <Button variant="primary" onClick={() => { setResolviendo({ aviso: a, modo: "atender" }); setMensaje(""); }}>Atender</Button>
                                        <Button onClick={() => { setResolviendo({ aviso: a, modo: "descartar" }); setMensaje(""); }}>Descartar</Button>
                                    </>
                                )}
                            </div>
                            {abierto === a.idSugerencia && <DetalleAviso aviso={a} />}
                        </li>
                    ))}
                </ul>
            )}

            {datos && datos.total > 0 && (
                <Paginacion total={datos.total} page={datos.pagina} pageSize={tamano} onPageChange={setPagina} onPageSizeChange={(n) => { setTamano(n); setPagina(1); }}
                    sizes={[5, 10, 25]} loading={cargando} itemLabel="avisos" />
            )}

            {resolviendo && <ModalResolver aviso={resolviendo.aviso} modo={resolviendo.modo} onClose={() => setResolviendo(null)} onHecho={terminado} />}
        </div>
    );
}
