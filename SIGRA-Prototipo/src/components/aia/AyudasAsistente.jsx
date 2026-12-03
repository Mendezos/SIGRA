import { useCallback, useEffect, useState } from "react";
import { Sparkles } from "lucide-react";
import { Button, FieldLabel, Notice, Pill } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { ApiError } from "../../services/apiClient";
import * as api from "../../services/aiaService";
import { TONO_ESTADO, leerPayload } from "./helpers";

// Mismas categorías que usa el servidor (AiaAyudasReglas.Categorias): permiten corregir la clasificación antes de aceptarla.
const CATEGORIAS = [
    "Batería y energía", "Antena y radiofrecuencia", "Audio (micrófono o parlante)", "Pantalla, teclado o botones",
    "Programación y software", "Daño físico o golpe", "Instalación o configuración", "Mantenimiento preventivo", "Otra",
];
const ORDEN = ["Clasificacion", "BorradorReporte", "Asignacion", "CasoSimilar"];

function Ayuda({ ayuda, umbral, puedeResolver, esGestion, ocupado, onDecidir }) {
    const payload = leerPayload(ayuda.payloadJson);
    const pendiente = ayuda.estado === "Pendiente";
    const [rechazando, setRechazando] = useState(false);
    const [motivo, setMotivo] = useState("");
    const [categoria, setCategoria] = useState(payload?.categoria ?? "Otra");
    const [error, setError] = useState("");
    const decideAsignacion = ayuda.tipo === "Asignacion";
    const revision = pendiente && ayuda.confianza != null && ayuda.confianza < umbral && ["Clasificacion", "Asignacion"].includes(ayuda.tipo);
    const puede = puedeResolver && (!decideAsignacion || esGestion);

    function aceptar() {
        const valor = ayuda.tipo === "Clasificacion" ? JSON.stringify({ categoria }) : null;
        onDecidir(ayuda, { estado: "Aceptada", valorFinalJson: valor }, decideAsignacion ? payload?.idTecnico : null);
    }
    function rechazar() {
        if (!motivo.trim()) return setError("Escriba el motivo por el que rechaza la ayuda.");
        onDecidir(ayuda, { estado: "Rechazada", motivo: motivo.trim() });
    }

    return (
        <div className="border rounded-lg p-4 mb-3" style={{ borderColor: COLORS.border }}>
            <div className="flex flex-wrap items-center gap-2 mb-1">
                <p className="text-sm" style={{ fontWeight: 600, color: COLORS.charcoal }}>{ayuda.titulo}</p>
                <Pill tone={TONO_ESTADO[ayuda.estado] ?? "neutral"}>{ayuda.estado}</Pill>
                {ayuda.confianza != null && <Pill tone={ayuda.confianza < umbral ? "warning" : "positive"}>Confianza {Math.round(ayuda.confianza)}%</Pill>}
            </div>
            {ayuda.sugerencia && <p className="text-sm whitespace-pre-wrap" style={{ color: COLORS.charcoal }}>{ayuda.sugerencia}</p>}
            {revision && <p className="text-xs mt-2" style={{ color: "#92400E" }}>La confianza está por debajo del {umbral}% que fijó el administrador: conviene revisarla con cuidado antes de aceptarla.</p>}
            {ayuda.tipo === "Asignacion" && Array.isArray(payload?.alternativas) && payload.alternativas.length > 0 && (
                <p className="text-xs mt-2" style={{ color: COLORS.muted }}>Otras opciones: {payload.alternativas.map((a) => `${a.tecnico} (${a.boletasAbiertas} abiertas${a.disponible ? "" : ", en gira"})`).join(" · ")}</p>
            )}
            {ayuda.estado === "Rechazada" && ayuda.motivo && <p className="text-xs mt-2" style={{ color: COLORS.muted }}>Motivo del rechazo: {ayuda.motivo}</p>}
            {pendiente && puede && !rechazando && (
                <div className="flex flex-wrap items-end gap-2 mt-3">
                    {ayuda.tipo === "Clasificacion" && (
                        <FieldLabel label="Categoría">
                            <select className={inputClass} style={inputStyle} value={categoria} onChange={(e) => setCategoria(e.target.value)}>
                                {CATEGORIAS.map((c) => <option key={c}>{c}</option>)}
                            </select>
                        </FieldLabel>
                    )}
                    <Button variant="primary" disabled={ocupado} onClick={aceptar}>{decideAsignacion ? "Aceptar y asignar..." : "Aceptar"}</Button>
                    <Button disabled={ocupado} onClick={() => { setRechazando(true); setError(""); }}>Rechazar</Button>
                </div>
            )}
            {pendiente && !puede && <p className="text-xs mt-3" style={{ color: COLORS.muted }}>{decideAsignacion ? "Solo el coordinador o el administrador deciden sobre la asignación." : "Su rol solo puede consultar esta ayuda."}</p>}
            {pendiente && rechazando && (
                <div className="mt-3 space-y-2">
                    <FieldLabel label="Motivo del rechazo *">
                        <textarea className={inputClass + " w-full"} style={inputStyle} rows={2} maxLength={500} value={motivo} onChange={(e) => { setMotivo(e.target.value); setError(""); }} />
                    </FieldLabel>
                    {error && <p role="alert" className="text-sm" style={{ color: COLORS.red }}>{error}</p>}
                    <div className="flex gap-2"><Button variant="danger" disabled={ocupado} onClick={rechazar}>Confirmar rechazo</Button><Button disabled={ocupado} onClick={() => setRechazando(false)}>Cancelar</Button></div>
                </div>
            )}
        </div>
    );
}

// AIA-002, 003 y 004: lo que el asistente propone en una boleta. Claude solo sugiere; las decisiones quedan registradas con el usuario
// que las toma, y asignar al técnico se confirma en la ventana normal de asignación.
export default function AyudasAsistente({ boleta, puedeResolver, esGestion, onAsignar }) {
    const [datos, setDatos] = useState(null);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");
    const [cargando, setCargando] = useState(true);
    const [generando, setGenerando] = useState(false);
    const [ocupado, setOcupado] = useState(false);

    const cargar = useCallback(async () => {
        try { setDatos(await api.listarAyudasBoletaAia(boleta.idTicket)); setError(""); }
        catch (e) { setError(e instanceof ApiError ? e.message : "No se pudieron cargar las ayudas del asistente."); }
        finally { setCargando(false); }
    }, [boleta.idTicket]);

    useEffect(() => {
        let activo = true;
        Promise.resolve().then(() => activo && cargar());
        return () => { activo = false; };
    }, [cargar]);

    async function generar() {
        setGenerando(true); setError(""); setMensaje("");
        try { setDatos(await api.generarAyudasBoletaAia(boleta.idTicket)); }
        catch (e) { setError(e instanceof ApiError ? e.message : "No se pudieron generar las ayudas."); }
        finally { setGenerando(false); }
    }

    async function decidir(ayuda, cuerpo, idTecnico) {
        setOcupado(true); setError(""); setMensaje("");
        try {
            await api.decidirAyudaAia(ayuda.idSugerencia, cuerpo);
            await cargar();
            if (cuerpo.estado === "Aceptada" && idTecnico) onAsignar?.(idTecnico);
            else setMensaje(cuerpo.estado === "Aceptada" ? "La ayuda quedó aceptada." : "La ayuda quedó rechazada.");
        } catch (e) { setError(e instanceof ApiError ? e.message : "No se pudo guardar la decisión."); }
        finally { setOcupado(false); }
    }

    const ayudas = (datos?.sugerencias ?? []).slice().sort((a, b) => ORDEN.indexOf(a.tipo) - ORDEN.indexOf(b.tipo));
    return (
        <section className="mb-5">
            <div className="flex flex-wrap items-center justify-between gap-2 mb-3">
                <h3 className="text-xs uppercase flex items-center gap-1.5" style={{ color: COLORS.muted }}><Sparkles size={14} />Ayudas del asistente</h3>
                <Button variant="primary" disabled={generando || ocupado} onClick={generar}>{generando ? "Analizando la boleta..." : ayudas.length ? "Actualizar ayudas" : "Generar ayudas"}</Button>
            </div>
            <p className="text-xs mb-4" style={{ color: COLORS.muted }}>El asistente solo propone: clasifica el problema, resume la boleta, sugiere un técnico y busca casos parecidos ya cerrados. Usted decide qué se acepta.</p>
            {error && <Notice tone="error">{error}</Notice>}
            {mensaje && <Notice>{mensaje}</Notice>}
            {datos?.avisos?.map((a) => <Notice key={a} tone="warning">{a}</Notice>)}
            {cargando && <p className="text-sm" style={{ color: COLORS.muted }}>Cargando...</p>}
            {!cargando && !error && ayudas.length === 0 && <p className="text-sm" style={{ color: COLORS.muted }}>Todavía no hay ayudas para esta boleta. Use «Generar ayudas» para que el asistente las prepare.</p>}
            {ORDEN.map((tipo) => ayudas.filter((a) => a.tipo === tipo).map((a) => (
                <Ayuda key={a.idSugerencia} ayuda={a} umbral={datos.umbralConfianza} puedeResolver={puedeResolver} esGestion={esGestion} ocupado={ocupado || generando} onDecidir={decidir} />
            )))}
        </section>
    );
}
