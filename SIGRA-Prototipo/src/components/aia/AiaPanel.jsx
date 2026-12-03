import { useCallback, useEffect, useState } from "react";
import { Tabs } from "../ui";
import { COLORS } from "../uiTheme";
import * as api from "../../services/aiaService";
import { hoyISO } from "../crm/helpers";
import AvisosAiaPanel from "./AvisosAiaPanel";
import RevisionAiaTab from "./RevisionAiaTab";
import ReglasAiaTab from "./ReglasAiaTab";
import HistorialAiaTab from "./HistorialAiaTab";

const PESTANAS = [
    { key: "avisos", label: "Avisos" },
    { key: "revision", label: "Revisión" },
    { key: "reglas", label: "Reglas" },
    { key: "historial", label: "Historial" },
];

// Módulo 6 (Agente de IA), solo administrador: avisos, revisión de sugerencias, reglas configurables e historial.
export default function AiaPanel() {
    const [pestana, setPestana] = useState("avisos");
    const [version, setVersion] = useState(0);
    const [resumen, setResumen] = useState({ avisos: null, revisar: null, hoy: null });

    const alCambiar = useCallback(() => setVersion((v) => v + 1), []);

    useEffect(() => {
        let activo = true;
        const total = (p) => p.then((d) => d.total).catch(() => null);
        Promise.all([
            total(api.listarAvisosAia("Pendiente", 1, 1)),
            total(api.listarRevisionAia("", 1, 1)),
            total(api.consultarHistorialAia({ ...api.FILTROS_HISTORIAL_VACIOS, desde: hoyISO(), hasta: hoyISO() }, 1, 1)),
        ]).then(([avisos, revisar, hoy]) => activo && setResumen({ avisos, revisar, hoy }));
        return () => {
            activo = false;
        };
    }, [version]);

    const valor = (n) => (n === null ? "Sin datos" : String(n));
    const metricas = [
        { label: "Avisos pendientes", value: valor(resumen.avisos) },
        { label: "Sugerencias por revisar", value: valor(resumen.revisar) },
        { label: "Acciones del agente hoy", value: valor(resumen.hoy) },
    ];

    return (
        <>
            <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mb-8 mt-6">
                {metricas.map((m) => (
                    <div key={m.label} className="rounded-lg p-4" style={{ backgroundColor: COLORS.greenTint }}>
                        <p className="text-xs mb-1" style={{ color: COLORS.muted }}>{m.label}</p>
                        <p className="text-2xl" style={{ color: COLORS.charcoal, fontWeight: 600 }}>{m.value}</p>
                    </div>
                ))}
            </div>
            <Tabs tabs={PESTANAS} active={pestana} onSelect={setPestana} label="Secciones del agente de IA" />
            {pestana === "avisos" && <AvisosAiaPanel onChanged={alCambiar} />}
            {pestana === "revision" && <RevisionAiaTab onChanged={alCambiar} />}
            {pestana === "reglas" && <ReglasAiaTab onChanged={alCambiar} />}
            {pestana === "historial" && <HistorialAiaTab />}
        </>
    );
}
