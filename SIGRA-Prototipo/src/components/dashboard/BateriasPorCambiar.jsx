import { useState } from "react";
import { AlertTriangle, ArrowRight, Download, XCircle } from "lucide-react";
import { Button, FieldLabel, Notice } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { generarInforme, guardarArchivo } from "../../services/inicioService";
import { SinDatos, Tarjeta } from "../charts/Tablero";
import { AVISO } from "../charts/paleta";

const fecha = (v) => String(v).slice(0, 10).split("-").reverse().join("/");

// Rojo: ya cumplió los 12 meses. Amarillo: le quedan 30 días o menos.
function urgencia(b) {
    return b.diasRestantes <= 0
        ? { color: AVISO.critico, fondo: "#FCEDEB", icono: XCircle, texto: b.diasRestantes === 0 ? "Vence hoy" : `Vencida hace ${-b.diasRestantes} días` }
        : { color: AVISO.atencion, fondo: "#FFF6E3", icono: AlertTriangle, texto: `${b.diasRestantes} ${b.diasRestantes === 1 ? "día" : "días"} restantes` };
}

export default function BateriasPorCambiar({ baterias, puedeRegistrar, onNavegar }) {
    const [cliente, setCliente] = useState("");
    const [error, setError] = useState("");
    const [exportando, setExportando] = useState(false);
    const clientes = [...new Set(baterias.map((b) => b.empresa))].sort((a, b) => a.localeCompare(b));
    const elegido = clientes.includes(cliente) ? cliente : "";
    const visibles = baterias.filter((b) => !elegido || b.empresa === elegido).sort((a, b) => a.diasRestantes - b.diasRestantes);
    const abrir = (b) => onNavegar?.({ moduleId: "alquiler", tab: "radios", id: b.idEquipo });

    async function exportar() {
        setError("");
        setExportando(true);
        try {
            guardarArchivo(await generarInforme({ clave: "baterias-proximas", cliente: elegido || null, formato: "excel" }), "baterias-por-cambiar.xlsx");
        } catch (e) {
            setError(e.message);
        } finally {
            setExportando(false);
        }
    }

    return (
        <Tarjeta titulo="Baterías por cambiar" subtitulo="Radios alquilados a 30 días o menos de cumplir el ciclo de 12 meses">
            {error && <Notice tone="error">{error}</Notice>}
            {baterias.length === 0 ? <SinDatos mensaje="No hay radios con la batería próxima a vencer." /> : (
                <>
                    <div className="flex flex-wrap items-end gap-3 mb-3">
                        <div className="w-64"><FieldLabel label="Cliente">
                            <select value={elegido} onChange={(e) => setCliente(e.target.value)} className={inputClass} style={inputStyle}>
                                <option value="">Todos los clientes</option>
                                {clientes.map((c) => <option key={c}>{c}</option>)}
                            </select>
                        </FieldLabel></div>
                        <p className="text-xs pb-3" style={{ color: COLORS.muted }}>
                            <strong style={{ color: COLORS.charcoal }}>{visibles.length}</strong> radio(s) · {visibles.filter((b) => b.diasRestantes <= 0).length} ya vencidas
                        </p>
                        <Button className="ml-auto" onClick={exportar} disabled={exportando}><Download size={14} className="inline mr-1.5" />{exportando ? "Exportando..." : "Exportar a Excel"}</Button>
                    </div>
                    <div className="overflow-auto max-h-80 rounded-xl" style={{ border: `1px solid ${COLORS.border}` }}>
                        <table className="w-full text-sm min-w-[640px]">
                            <thead>
                                <tr className="text-left" style={{ backgroundColor: COLORS.greenTint }}>
                                    {["Número de serie", "Cliente", "Instalada el", "Urgencia"].map((c) => <th key={c} scope="col" className="px-3 py-2 text-xs">{c}</th>)}
                                    <th scope="col" className="px-3 py-2"><span className="sr-only">Acciones</span></th>
                                </tr>
                            </thead>
                            <tbody>
                                {visibles.map((b) => {
                                    const u = urgencia(b);
                                    return (
                                        <tr key={b.idEquipo} onClick={() => abrir(b)} className="cursor-pointer hover:bg-[#FAFAFA]" style={{ borderTop: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}>
                                            <td className="px-3 py-2" style={{ fontWeight: 600 }}>{b.numeroSerie}</td>
                                            <td className="px-3 py-2">{b.empresa}</td>
                                            <td className="px-3 py-2 whitespace-nowrap">{fecha(b.fechaCambio)}</td>
                                            <td className="px-3 py-2">
                                                <span className="inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs whitespace-nowrap" style={{ backgroundColor: u.fondo, fontWeight: 600 }}>
                                                    <u.icono size={13} color={u.color} />{u.texto}
                                                </span>
                                            </td>
                                            <td className="px-3 py-2 text-right">
                                                <Button className="whitespace-nowrap" onClick={(e) => { e.stopPropagation(); abrir(b); }} aria-label={`${puedeRegistrar ? "Registrar cambio" : "Abrir ficha"} del radio ${b.numeroSerie}`}>
                                                    {puedeRegistrar ? "Registrar cambio" : "Abrir ficha"} <ArrowRight size={13} className="inline" />
                                                </Button>
                                            </td>
                                        </tr>
                                    );
                                })}
                            </tbody>
                        </table>
                    </div>
                </>
            )}
        </Tarjeta>
    );
}
