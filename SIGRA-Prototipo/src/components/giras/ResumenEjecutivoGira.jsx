import { useEffect, useState } from "react";
import { FileText } from "lucide-react";
import Modal from "../Modal";
import { Notice } from "../ui";
import { obtenerResumenEjecutivoGira } from "../../services/girasService";

const mensajes = {
    SinDatos: "No hay información suficiente para generar un resumen",
    NoDisponible: "El asistente no pudo generar el resumen. Consulte los datos registrados de las boletas.",
    NoGenerado: "Esta gira no tiene un resumen ejecutivo guardado.",
};

export default function ResumenEjecutivoGira({ gira, onClose }) {
    const [resumen, setResumen] = useState(null);
    const [error, setError] = useState(false);

    useEffect(() => {
        let activo = true;
        obtenerResumenEjecutivoGira(gira.idGira)
            .then(datos => { if (activo) setResumen(datos); })
            .catch(() => { if (activo) setError(true); });
        return () => { activo = false; };
    }, [gira.idGira]);

    return <Modal open title="Resumen ejecutivo" subtitle={`GIR-${gira.idGira} · ${gira.nombre}`}
        icon={FileText} width="max-w-3xl" onClose={onClose}>
        <div className="space-y-4 text-sm">
            {error && <Notice tone="error">No se pudo consultar el resumen. Cierre esta ventana e inténtelo de nuevo.</Notice>}
            {!error && !resumen && <p role="status" className="text-gray-600">Cargando resumen…</p>}
            {resumen?.estado === "NoDisponible" && <Notice tone="warning">{mensajes.NoDisponible}</Notice>}
            {resumen && resumen.estado !== "NoDisponible" && mensajes[resumen.estado] &&
                <p role="status" className="rounded-xl border border-gray-200 p-4 text-gray-600">{mensajes[resumen.estado]}</p>}
            {resumen?.texto && <section className="rounded-xl border border-gray-200 bg-[#F6FAF5] p-4">
                <h3 className="mb-2 font-semibold">Resumen generado por IA</h3>
                <p className="whitespace-pre-wrap break-words">{resumen.texto}</p>
            </section>}
            {resumen?.detalle && <section className="rounded-xl border border-gray-200 p-4">
                <h3 className="mb-3 font-semibold">Boletas cerradas incluidas ({resumen.cantidadBoletas})</h3>
                <p className="whitespace-pre-wrap break-words">{resumen.detalle}</p>
            </section>}
        </div>
    </Modal>;
}
