import { useCallback, useEffect, useState } from "react";
import { Download, FileText } from "lucide-react";
import Modal from "../Modal";
import { Button, FieldLabel, Notice } from "../ui";
import VistaInforme from "./VistaInforme";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import * as api from "../../services/inicioService";

const extension = (formato) => (formato.toLowerCase() === "pdf" ? "pdf" : "xlsx");

// Generador de informes: el documento se arma en el servidor y queda guardado para volver a descargarlo.
export default function Informes() {
    const [tipos, setTipos] = useState(null);
    const [recientes, setRecientes] = useState([]);
    const [datos, setDatos] = useState({ clave: "", desde: "", hasta: "", numeroSerie: "", formato: "pdf" });
    const [error, setError] = useState("");
    const [aviso, setAviso] = useState("");
    const [generando, setGenerando] = useState(false);
    const [vista, setVista] = useState(null);

    const cargarRecientes = useCallback(() => api.listarInformes().then(setRecientes).catch(() => {}), []);

    useEffect(() => {
        let vivo = true;
        api.tiposInforme()
            .then((lista) => {
                if (!vivo) return;
                setTipos(lista);
                setDatos((d) => ({ ...d, clave: lista[0]?.clave ?? "" }));
            })
            .catch((e) => { if (vivo) { setTipos([]); setError(e.message); } });
        Promise.resolve().then(() => vivo && cargarRecientes());
        return () => { vivo = false; };
    }, [cargarRecientes]);

    if (tipos && tipos.length === 0 && !error) return null;

    const tipo = tipos?.find((t) => t.clave === datos.clave);
    const campo = (clave) => (e) => { setDatos((d) => ({ ...d, [clave]: e.target.value })); setError(""); setAviso(""); };

    // Revisa lo obligatorio y devuelve la solicitud lista para el servidor.
    function solicitud() {
        setError("");
        setAviso("");
        if (tipo?.requierePeriodo && (!datos.desde || !datos.hasta)) {
            setError("Indique el período del informe: fecha desde y fecha hasta.");
            return null;
        }
        if (tipo?.requiereSerie && !datos.numeroSerie.trim()) {
            setError("Indique el número de serie del equipo.");
            return null;
        }
        return { ...datos, desde: datos.desde || null, hasta: datos.hasta || null };
    }

    async function ver() {
        const pedido = solicitud();
        if (!pedido) return;
        setGenerando(true);
        try {
            setVista(await api.verInforme(pedido));
        } catch (err) {
            setError(err.message);
        } finally {
            setGenerando(false);
        }
    }

    async function generar(e) {
        e.preventDefault();
        const pedido = solicitud();
        if (!pedido) return;
        setGenerando(true);
        try {
            const blob = await api.generarInforme(pedido);
            api.guardarArchivo(blob, `${datos.clave}.${extension(datos.formato)}`);
            setAviso("Informe generado y descargado.");
            await cargarRecientes();
        } catch (err) {
            setError(err.message);
        } finally {
            setGenerando(false);
        }
    }

    async function descargar(informe) {
        setError("");
        try {
            api.guardarArchivo(await api.descargarInforme(informe.idInforme), `${informe.titulo}.${extension(informe.formato)}`);
        } catch (err) {
            setError(err.message);
        }
    }

    return (
        <section className="rounded-2xl bg-white p-5" style={{ border: `1px solid ${COLORS.border}` }} aria-labelledby="titulo-informes">
            <h2 id="titulo-informes" className="text-lg mb-3" style={{ color: COLORS.charcoal, fontWeight: 600 }}>Generar informe</h2>
            {error && <Notice tone="error">{error}</Notice>}
            {aviso && <Notice>{aviso}</Notice>}
            <form onSubmit={generar} noValidate className="space-y-3">
                <FieldLabel label="Tipo de informe *">
                    <select className={inputClass} style={inputStyle} value={datos.clave} onChange={campo("clave")} disabled={!tipos}>
                        {(tipos ?? []).map((t) => <option key={t.clave} value={t.clave}>{t.nombre}</option>)}
                    </select>
                </FieldLabel>
                {tipo?.requierePeriodo && (
                    <div className="grid grid-cols-2 gap-3">
                        <FieldLabel label="Desde *"><input type="date" className={inputClass} style={inputStyle} value={datos.desde} onChange={campo("desde")} /></FieldLabel>
                        <FieldLabel label="Hasta *"><input type="date" className={inputClass} style={inputStyle} value={datos.hasta} onChange={campo("hasta")} /></FieldLabel>
                    </div>
                )}
                {tipo?.requiereSerie && (
                    <FieldLabel label="Número de serie *"><input className={inputClass} style={inputStyle} value={datos.numeroSerie} onChange={campo("numeroSerie")} placeholder="Ej. SN-88213" /></FieldLabel>
                )}
                <FieldLabel label="Formato *">
                    <select className={inputClass} style={inputStyle} value={datos.formato} onChange={campo("formato")}>
                        <option value="pdf">PDF</option>
                        <option value="excel">Excel</option>
                    </select>
                </FieldLabel>
                <div className="flex flex-wrap gap-2">
                    <Button className="flex-1" disabled={generando || !tipo} onClick={ver}>Ver en pantalla</Button>
                    <Button type="submit" variant="primary" className="flex-1" disabled={generando || !tipo}>{generando ? "Generando..." : "Generar informe"}</Button>
                </div>
            </form>
            {recientes.length > 0 && (
                <div className="mt-5 pt-4" style={{ borderTop: `1px solid ${COLORS.border}` }}>
                    <h3 className="text-sm mb-2" style={{ color: COLORS.charcoal, fontWeight: 600 }}>Mis informes recientes</h3>
                    <ul className="space-y-1.5">
                        {recientes.map((r) => (
                            <li key={r.idInforme} className="flex items-center gap-2 text-xs">
                                <FileText size={14} className="shrink-0" color={COLORS.muted} aria-hidden="true" />
                                <span className="min-w-0 flex-1" style={{ color: COLORS.charcoal }}>
                                    <span className="block truncate">{r.titulo}</span>
                                    <span className="block truncate" style={{ color: COLORS.muted }}>{r.periodo} · {r.formato}</span>
                                </span>
                                <button type="button" onClick={() => descargar(r)} aria-label={`Descargar ${r.titulo}, ${r.periodo}, ${r.formato}`} className="shrink-0 p-1.5 rounded-lg" style={{ border: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}>
                                    <Download size={14} />
                                </button>
                            </li>
                        ))}
                    </ul>
                </div>
            )}
            {vista && (
                <Modal open onClose={() => setVista(null)} title={vista.titulo} subtitle={vista.periodo} icon={FileText} width="max-w-4xl"
                    footer={<Button onClick={() => setVista(null)}>Cerrar</Button>}>
                    <VistaInforme tabla={vista} />
                </Modal>
            )}
        </section>
    );
}
