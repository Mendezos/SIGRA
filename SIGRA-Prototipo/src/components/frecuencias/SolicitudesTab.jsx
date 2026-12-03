import { useCallback, useEffect, useState } from "react";
import { Plus } from "lucide-react";
import { Button, Notice } from "../ui";
import { ApiError } from "../../services/apiClient";
import * as api from "../../services/frecuenciasService";
import SolicitudDetalleModal from "./SolicitudDetalleModal";
import AuditoriaSolicitudModal from "./AuditoriaSolicitudModal";
import CancelarSolicitudModal from "./CancelarSolicitudModal";
import OtorgamientoFormModal from "./OtorgamientoFormModal";
import SolicitudFormModal from "./SolicitudFormModal";
import FiltrosSolicitudes from "./FiltrosSolicitudes";
import TablaUrgencia, { FiltrosPorEstado } from "./TablaUrgencia";
import { esVendedor, fechaCorta, puedeRegistrarSolicitud } from "./helpers";

const FILTROS_VACIOS = { texto: "", cliente: "", estado: "", idVendedor: "", zona: "" };
const hayCriterios = (f) => Object.values(f).some((v) => String(v).trim() !== "");

export default function SolicitudesTab({ user, abrirId, onAbierta }) {
    const canRegistrar = puedeRegistrarSolicitud(user);
    const [todas, setTodas] = useState([]);
    const [solicitudes, setSolicitudes] = useState([]);
    const [filtros, setFiltros] = useState(FILTROS_VACIOS);
    const [aplicados, setAplicados] = useState(FILTROS_VACIOS);
    const [cargando, setCargando] = useState(true);
    const [buscando, setBuscando] = useState(false);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");
    const [registrando, setRegistrando] = useState(false);
    const [renovando, setRenovando] = useState(null);
    const [detalle, setDetalle] = useState(null);
    const [otorgando, setOtorgando] = useState(null);
    const [cancelando, setCancelando] = useState(null);
    const [auditando, setAuditando] = useState(null);

    const hayFiltros = hayCriterios(aplicados);
    const puedeFiltrarVendedor = !esVendedor(user.role);

    // Los criterios de texto se aplican una fracción de segundo después de dejar de escribir.
    useEffect(() => {
        const espera = setTimeout(() => setAplicados(filtros), 350);
        return () => clearTimeout(espera);
    }, [filtros]);

    // "todas" alimenta los contadores por estado; "solicitudes" es lo que muestra la tabla con los filtros aplicados.
    const cargar = useCallback(async () => {
        setBuscando(true);
        try {
            const lista = await api.listarSolicitudes();
            setTodas(lista);
            setSolicitudes(hayFiltros ? await api.listarSolicitudes(aplicados) : lista);
            setError("");
        } catch (e) {
            setError(e instanceof ApiError ? e.message : "No se pudieron cargar las solicitudes.");
        } finally {
            setCargando(false);
            setBuscando(false);
        }
    }, [aplicados, hayFiltros]);

    function limpiarFiltros() {
        setFiltros(FILTROS_VACIOS);
        setAplicados(FILTROS_VACIOS);
    }

    useEffect(() => {
        let activo = true;
        Promise.resolve().then(() => activo && cargar());
        return () => {
            activo = false;
        };
    }, [cargar]);

    // Llegada desde otra pestaña (por ejemplo, desde una alerta): abre el detalle de esa solicitud.
    useEffect(() => {
        if (!abrirId) return;
        let activo = true;
        api.obtenerSolicitud(abrirId)
            .then((s) => activo && setDetalle(s))
            .catch((e) => activo && setError(e instanceof ApiError ? e.message : "No se pudo abrir la solicitud."))
            .finally(() => activo && onAbierta?.());
        return () => {
            activo = false;
        };
    }, [abrirId, onAbierta]);

    return (
        <div>
            {mensaje && <Notice>{mensaje}</Notice>}
            {error && <Notice tone="error">{error}</Notice>}

            {canRegistrar && (
                <div className="flex justify-end mb-4">
                    <Button variant="primary" className="flex items-center gap-1.5" onClick={() => { setMensaje(""); setRegistrando(true); }}>
                        <Plus size={15} /> Nueva solicitud
                    </Button>
                </div>
            )}

            {/* Los botones por estado y el filtro "Estado del trámite" son el mismo criterio. */}
            <FiltrosPorEstado todas={todas} estado={filtros.estado} onElegir={(estado) => setFiltros((f) => ({ ...f, estado }))} />

            <FiltrosSolicitudes
                filtros={filtros}
                onChange={setFiltros}
                onLimpiar={limpiarFiltros}
                hayFiltros={hayFiltros}
                puedeFiltrarVendedor={puedeFiltrarVendedor}
                total={solicitudes.length}
            />

            <TablaUrgencia
                solicitudes={solicitudes}
                cargando={cargando || buscando}
                onVer={setDetalle}
                mensajeVacio={hayFiltros ? api.MENSAJE_SIN_RESULTADOS : "Todavía no hay solicitudes de frecuencia registradas."}
            />

            {(registrando || renovando) && (
                <SolicitudFormModal
                    user={user}
                    renovacionDe={renovando}
                    onClose={() => {
                        if (renovando) setDetalle(renovando);
                        setRegistrando(false);
                        setRenovando(null);
                    }}
                    onSaved={async (guardada) => {
                        const origen = renovando;
                        setRegistrando(false);
                        setRenovando(null);
                        setMensaje(
                            `La solicitud ${api.codigoSolicitud(guardada.idSolicitud)} se registró con estado "${guardada.estado}" y quedó asignada a ${guardada.vendedor}.` +
                                (origen ? ` Quedó vinculada como renovación de ${api.codigoSolicitud(origen.idSolicitud)}, que pasó a "En renovación".` : "") +
                                (guardada.cantidadDocumentos > 0 ? ` Se adjuntaron ${guardada.cantidadDocumentos} documento(s).` : "")
                        );
                        await cargar();
                        setDetalle(guardada);
                    }}
                />
            )}

            {otorgando && (
                <OtorgamientoFormModal
                    solicitud={otorgando}
                    onClose={() => { setDetalle(otorgando); setOtorgando(null); }}
                    onSaved={async (otorgada) => {
                        setOtorgando(null);
                        setMensaje(
                            `Se registró el otorgamiento de la solicitud ${api.codigoSolicitud(otorgada.idSolicitud)}. La frecuencia quedó "${otorgada.estado}" y vence el ${fechaCorta(otorgada.fechaVencimiento)}.` +
                                (otorgada.idSolicitudOrigen ? ` La frecuencia ${api.codigoSolicitud(otorgada.idSolicitudOrigen)} quedó "Renovada" y esta nueva frecuencia inicia su propio ciclo de alertas (6 meses, 3 meses y 30 días).` : "")
                        );
                        await cargar();
                        setDetalle(otorgada);
                    }}
                />
            )}

            {auditando && (
                <AuditoriaSolicitudModal
                    solicitud={auditando}
                    onClose={() => { setDetalle(auditando); setAuditando(null); }}
                />
            )}

            {cancelando && (
                <CancelarSolicitudModal
                    solicitud={cancelando}
                    onClose={() => { setDetalle(cancelando); setCancelando(null); }}
                    onCancelada={async (cancelada) => {
                        setCancelando(null);
                        setMensaje(
                            `La solicitud ${api.codigoSolicitud(cancelada.idSolicitud)} se canceló. Se registró el motivo y la fecha, y se detuvieron sus alertas de vencimiento.`
                        );
                        await cargar();
                        setDetalle(cancelada);
                    }}
                />
            )}

            {detalle && (
                <SolicitudDetalleModal
                    solicitud={detalle}
                    canAdjuntar={canRegistrar}
                    onOtorgar={() => { setOtorgando(detalle); setDetalle(null); }}
                    onRenovar={() => { setRenovando(detalle); setDetalle(null); }}
                    onCancelar={() => { setCancelando(detalle); setDetalle(null); }}
                    onAuditoria={() => { setAuditando(detalle); setDetalle(null); }}
                    onVerSolicitud={async (id) => {
                        try {
                            setDetalle(await api.obtenerSolicitud(id));
                        } catch (e) {
                            setError(e instanceof ApiError ? e.message : "No se pudo abrir la solicitud.");
                        }
                    }}
                    onDocumentosCambiaron={cargar}
                    onClose={() => setDetalle(null)}
                />
            )}
        </div>
    );
}
