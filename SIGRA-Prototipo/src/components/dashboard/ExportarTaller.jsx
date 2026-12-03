import { useState } from "react";
import { CalendarClock, FileSpreadsheet, FileText, Send } from "lucide-react";
import Modal from "../Modal";
import { Button, FieldLabel, Notice } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { guardarArchivo } from "../../services/inicioService";
import * as api from "../../services/reporteTecnicoService";

const DIAS = ["Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo"];

// DAR-029: exporta lo que se está viendo (con sus filtros) y programa el envío semanal.
export default function ExportarTaller({ filtros, correoUsuario, deshabilitado }) {
    const [error, setError] = useState("");
    const [exportando, setExportando] = useState("");
    const [abierto, setAbierto] = useState(false);
    const [programacion, setProgramacion] = useState(null);
    const [datos, setDatos] = useState({ formato: "pdf", diaSemana: 1, correo: correoUsuario ?? "" });
    const [mensaje, setMensaje] = useState("");
    const [errorModal, setErrorModal] = useState("");
    const [ocupado, setOcupado] = useState(false);

    async function exportar(formato) {
        setError("");
        setExportando(formato);
        try {
            guardarArchivo(await api.exportarDashboardTecnico({ ...filtros, formato }), `dashboard-tecnico.${formato === "pdf" ? "pdf" : "xlsx"}`);
        } catch (e) {
            setError(e.message);
        } finally {
            setExportando("");
        }
    }

    async function abrirProgramacion() {
        setAbierto(true);
        setMensaje("");
        setErrorModal("");
        try {
            const actual = (await api.obtenerProgramacion())?.programacion ?? null;
            setProgramacion(actual);
            if (actual) setDatos({ formato: actual.formato, diaSemana: actual.diaSemana, correo: actual.correo });
        } catch (e) {
            setErrorModal(e.message);
        }
    }

    async function ejecutar(accion, exito) {
        setOcupado(true);
        setMensaje("");
        setErrorModal("");
        try {
            const r = await accion();
            setMensaje(exito(r));
        } catch (e) {
            setErrorModal(e.message);
        } finally {
            setOcupado(false);
        }
    }

    const guardar = (e) => {
        e.preventDefault();
        ejecutar(() => api.guardarProgramacion({ ...datos, diaSemana: Number(datos.diaSemana) }), (r) => {
            setProgramacion(r);
            return `Envío programado: cada ${DIAS[r.diaSemana - 1].toLowerCase()} a ${r.correo}.`;
        });
    };

    return (
        <>
            <div className="flex flex-wrap items-center justify-end gap-2">
                <Button onClick={() => exportar("pdf")} disabled={deshabilitado || Boolean(exportando)}><FileText size={14} className="inline mr-1.5" />{exportando === "pdf" ? "Exportando..." : "Exportar a PDF"}</Button>
                <Button onClick={() => exportar("excel")} disabled={deshabilitado || Boolean(exportando)}><FileSpreadsheet size={14} className="inline mr-1.5" />{exportando === "excel" ? "Exportando..." : "Exportar a Excel"}</Button>
                <Button onClick={abrirProgramacion}><CalendarClock size={14} className="inline mr-1.5" />Envío semanal</Button>
            </div>
            {error && <Notice tone="error">{error}</Notice>}
            {abierto && (
                <Modal open onClose={() => setAbierto(false)} title="Envío semanal del reporte técnico" subtitle="Incluye los datos de los últimos 7 días." icon={CalendarClock}>
                    {mensaje && <Notice>{mensaje}</Notice>}
                    {errorModal && <Notice tone="error">{errorModal}</Notice>}
                    <form onSubmit={guardar} className="space-y-4">
                        <div className="grid grid-cols-2 gap-3">
                            <FieldLabel label="Día de envío">
                                <select className={inputClass} style={inputStyle} value={datos.diaSemana} onChange={(e) => setDatos((d) => ({ ...d, diaSemana: e.target.value }))}>
                                    {DIAS.map((d, i) => <option key={d} value={i + 1}>{d}</option>)}
                                </select>
                            </FieldLabel>
                            <FieldLabel label="Formato">
                                <select className={inputClass} style={inputStyle} value={datos.formato} onChange={(e) => setDatos((d) => ({ ...d, formato: e.target.value }))}>
                                    <option value="pdf">PDF</option>
                                    <option value="excel">Excel</option>
                                </select>
                            </FieldLabel>
                        </div>
                        <FieldLabel label="Correo que recibe el reporte">
                            <input type="email" required className={inputClass} style={inputStyle} value={datos.correo} onChange={(e) => setDatos((d) => ({ ...d, correo: e.target.value }))} />
                        </FieldLabel>
                        <p className="text-xs" style={{ color: COLORS.muted }}>Solo se puede enviar a cuentas activas del sistema.</p>
                        <div className="flex flex-wrap justify-end gap-2 pt-2">
                            {programacion && <Button variant="danger" disabled={ocupado} onClick={() => ejecutar(api.cancelarProgramacion, () => { setProgramacion(null); return "Se canceló el envío semanal."; })}>Cancelar envío</Button>}
                            {programacion && <Button disabled={ocupado} onClick={() => ejecutar(api.enviarReporteAhora, (r) => r.mensaje)}><Send size={14} className="inline mr-1.5" />Enviar ahora</Button>}
                            <Button type="submit" variant="primary" disabled={ocupado}>Guardar programación</Button>
                        </div>
                    </form>
                </Modal>
            )}
        </>
    );
}
