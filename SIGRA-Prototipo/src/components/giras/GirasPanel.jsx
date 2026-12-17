import { useEffect, useState } from "react";
import { Button, FieldLabel, Notice, Paginacion, Tabs } from "../ui";
import { ArrowDown, ArrowUp, ChevronDown, Eye, MapPin, Plus, Route, Settings, Zap } from "lucide-react";
import Modal from "../Modal";
import StatusBadge from "../StatusBadge";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { actualizarEquipos, agregarCliente, cancelarGira, cerrarGira, crearGira, crearGiraExpress, crearVehiculoGira, formalizarGiraExpress, guardarConfiguracionGiras, guardarCoordenadasGira, listarGiras, obtenerChecklist, obtenerClientes, obtenerConfiguracionGiras, obtenerEquipos, obtenerParadas, obtenerTecnicos, obtenerTecnicosGira, obtenerVehiculos, obtenerVentasGira, operarGiraTecnico, ordenarParadas, quitarCliente } from "../../services/girasService";
import * as ticketsApi from "../../services/ticketsService";
import TrabajoTicketModal from "../tickets/TrabajoTicketModal";
import CalendarioGiras from "./CalendarioGiras";
import ReportesGiras from "./ReportesGiras";
import AuditoriaGiras from "./AuditoriaGiras";
import ResumenEjecutivoGira from "./ResumenEjecutivoGira";
import { rolPermitido } from "../../utils/roles";
import SitioInstalacionForm from "./SitioInstalacionForm";
import { sitioInstalacionInicial, sitioListoParaPlanificar } from "./sitioInstalacion";
import { formatearFechaAgenda, formatearFechaHora } from "../../utils/format";

const inicial = { nombre: "", tipo: "Programada", fechaInicio: "", objetivo: "", idVehiculo: "", tecnicos: [] };
const cierreInicial = { observaciones: "", incidentes: "", atencionAdicional: "", excepcionRegreso: "", motivoBoletasAbiertas: "", salidaManual: "", regresoManual: "" };
const MIN_MOTIVO_BOLETAS = 10;

// Duración real de la gira: de la salida al regreso registrados.
function duracionReal(minutos) {
    if (minutos == null) return "sin registrar";
    if (minutos < 1) return "menos de 1 min";
    const h = Math.floor(minutos / 60), m = minutos % 60;
    return h > 0 ? `${h} h ${m} min` : `${m} min`;
}

function distancia(a, b) {
    const radianes = valor => valor * Math.PI / 180;
    const diferenciaLatitud = radianes(b.latitud - a.latitud);
    const diferenciaLongitud = radianes(b.longitud - a.longitud);
    const termino = Math.sin(diferenciaLatitud / 2) ** 2 +
        Math.cos(radianes(a.latitud)) * Math.cos(radianes(b.latitud)) * Math.sin(diferenciaLongitud / 2) ** 2;
    return 2 * Math.atan2(Math.sqrt(termino), Math.sqrt(Math.max(0, 1 - termino)));
}

// Las horas reales (salida y regreso) se guardan en UTC y se muestran en hora de Costa Rica, dd/mm/aaaa.
const fechaCostaRica = (fecha) => formatearFechaHora(fecha, "Sin registrar");

export default function GirasPanel({ user, onNavigate }) {
    const [form, setForm] = useState(inicial);
    const [sitioInstalacion, setSitioInstalacion] = useState(sitioInstalacionInicial);
    const [tecnicos, setTecnicos] = useState([]);
    const [vehiculos, setVehiculos] = useState([]);
    const [vehiculoAbierto, setVehiculoAbierto] = useState(false);
    const [vehiculoNuevo, setVehiculoNuevo] = useState({ placa: "", descripcion: "" });
    const [giras, setGiras] = useState([]);
    const [historial, setHistorial] = useState(false);
    const [pagina, setPagina] = useState(1);
    const [tamano, setTamano] = useState(10);
    const [vista, setVista] = useState("lista");
    const [configAbierta, setConfigAbierta] = useState(false);
    const [creacion, setCreacion] = useState(null);
    const [mensaje, setMensaje] = useState(null);
    const [confirmacion, setConfirmacion] = useState(false);
    const [guardando, setGuardando] = useState(false);
    const [giraCancelar, setGiraCancelar] = useState(null);
    const [motivo, setMotivo] = useState("");
    const [tabDetalle, setTabDetalle] = useState("ruta");
    const [agregandoCliente, setAgregandoCliente] = useState(false);
    const [giraDetalle, setGiraDetalle] = useState(null);
    const [paradas, setParadas] = useState([]);
    const [clientes, setClientes] = useState([]);
    const [tecnicosGira, setTecnicosGira] = useState([]);
    const [cliente, setCliente] = useState("");
    const [tecnico, setTecnico] = useState("");
    const [duracion, setDuracion] = useState("60");
    const [arrastrada, setArrastrada] = useState(null);
    const [paradaQuitar, setParadaQuitar] = useState(null);
    const [equiposDisponibles, setEquiposDisponibles] = useState([]);
    const [equipoManual, setEquipoManual] = useState("");
    const [paradaEquipo, setParadaEquipo] = useState(null);
    const [checklist, setChecklist] = useState([]);
    const [boletaTrabajo, setBoletaTrabajo] = useState(null);
    const [giraCerrar, setGiraCerrar] = useState(null);
    const [giraResumen, setGiraResumen] = useState(null);
    const [cierre, setCierre] = useState(cierreInicial);
    const [confirmarCierre, setConfirmarCierre] = useState({ regresos: false, boletas: false, stock: false });
    const [advertenciaCierre, setAdvertenciaCierre] = useState("");
    const [express, setExpress] = useState({ idCliente: "", idTecnico: "", motivo: "" });
    const [formalizacion, setFormalizacion] = useState({ nombre: "", objetivo: "", idVehiculo: "", tecnicos: [] });
    const [confirmarFormalizacion, setConfirmarFormalizacion] = useState(false);
    const [ventasCierre, setVentasCierre] = useState([]);
    const [paradasCierre, setParadasCierre] = useState([]);
    const [ventasDetalle, setVentasDetalle] = useState([]);
    const [jornada, setJornada] = useState(480);
    const [coordenadas, setCoordenadas] = useState(null);
    const [propuesta, setPropuesta] = useState(null);
    const [equiposChecklist, setEquiposChecklist] = useState({});
    const [conflictoChecklist, setConflictoChecklist] = useState(null);
    const esTecnico = user.role === "Técnico";
    const puedeCrear = rolPermitido(user.role, ["Coordinador técnico"]) && user.permisos?.some(p => p.idModulo === 8 && p.escritura);
    const puedeConsultarResumen = rolPermitido(user.role, ["Coordinador técnico", "Administrador del sistema", "Gerente"]) &&
        user.permisos?.some(p => p.idModulo === 8 && p.lectura);
    const puedeCancelar = rolPermitido(user.role, ["Coordinador técnico", "Administrador del sistema"]) && user.permisos?.some(p => p.idModulo === 8 && p.eliminacion);

    useEffect(() => {
        Promise.all([listarGiras(historial), puedeCrear ? obtenerTecnicos() : Promise.resolve([]), puedeCrear ? obtenerVehiculos() : Promise.resolve([]), puedeCrear ? obtenerClientes() : Promise.resolve([]), puedeCrear || esTecnico ? obtenerEquipos() : Promise.resolve([]), obtenerConfiguracionGiras()])
            .then(([g, t, v, c, e, config]) => { setGiras(g); setTecnicos(t); setVehiculos(v); setClientes(c); setEquiposDisponibles(e); setJornada(config.minutosJornada); })
            .catch(error => setMensaje({ tone: "error", text: error.message }));
    }, [puedeCrear, esTecnico, historial]);

    function cambiar(campo, valor) {
        setForm(actual => ({ ...actual, [campo]: valor }));
        setConfirmacion(false);
        setMensaje(null);
    }

    async function guardar(confirmar = false) {
        if (form.tipo === "Instalacion" && !sitioListoParaPlanificar(sitioInstalacion)) {
            setMensaje({ tone: "error", text: "Complete la verificación del sitio de instalación." });
            return;
        }
        if (!form.tecnicos.length) {
            setMensaje({ tone: "error", text: "Debe asignar al menos un técnico a la gira" });
            return;
        }
        setGuardando(true);
        setMensaje(null);
        try {
            const sitio = form.tipo === "Instalacion" ? {
                nombre: sitioInstalacion.nombre,
                latitud: Number(sitioInstalacion.latitud),
                longitud: Number(sitioInstalacion.longitud),
                propiedadRadifax: sitioInstalacion.propiedad === "radifax",
                resultadoCobertura: sitioInstalacion.resultadoCobertura || null,
                referenciaAnalisis: sitioInstalacion.referenciaAnalisis || null,
                referenciaPermiso: sitioInstalacion.referenciaPermiso || null,
            } : null;
            const resultado = await crearGira({ ...form, sitioInstalacion: sitio, idVehiculo: form.idVehiculo ? Number(form.idVehiculo) : null, confirmarTecnicosOcupados: confirmar });
            setForm(inicial);
            setSitioInstalacion(sitioInstalacionInicial);
            setCreacion(null);
            setConfirmacion(false);
            setMensaje({ tone: "success", text: `La gira ${resultado.codigo} se creó en estado ${resultado.estado}.` });
            listarGiras(historial).then(setGiras).catch(() => {
                setMensaje({ tone: "warning", text: `La gira ${resultado.codigo} se creó. Actualice la página para consultar el listado.` });
            });
        } catch (error) {
            setConfirmacion(error.codigo === "TECNICO_OCUPADO");
            setMensaje({ tone: error.codigo === "TECNICO_OCUPADO" ? "warning" : "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function guardarExpress(event) {
        event.preventDefault();
        setGuardando(true);
        setMensaje(null);
        try {
            const resultado = await crearGiraExpress({ idCliente: Number(express.idCliente), idTecnico: Number(express.idTecnico), motivo: express.motivo });
            setExpress({ idCliente: "", idTecnico: "", motivo: "" });
            setCreacion(null);
            setMensaje({ tone: "success", text: `Se creó la gira express ${resultado.codigo} y su boleta.` });
            listarGiras(historial).then(setGiras).catch(() =>
                setMensaje({ tone: "warning", text: "La gira express se creó. Actualice el listado para consultarla." }));
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function cancelar(event) {
        event.preventDefault();
        setGuardando(true);
        try {
            await cancelarGira(giraCancelar, motivo);
            setGiraCancelar(null);
            setMotivo("");
            setMensaje({ tone: "success", text: "La gira fue cancelada." });
            listarGiras(historial).then(setGiras).catch(() => {
                setMensaje({ tone: "warning", text: "La gira fue cancelada. Actualice la página para consultar el listado." });
            });
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function guardarCierre(event, confirmaciones = confirmarCierre) {
        event?.preventDefault();
        setGuardando(true);
        setMensaje(null);
        let cierreExitoso = false;
        const idGiraCerrada = giraCerrar.idGira;
        try {
            await cerrarGira(idGiraCerrada, {
                ...cierre,
                salidaManual: cierre.salidaManual || null,
                regresoManual: cierre.regresoManual || null,
                confirmarRegresosPendientes: confirmaciones.regresos,
                confirmarBoletasPendientes: confirmaciones.boletas,
                confirmarSinStock: confirmaciones.stock,
                ventas: ventasCierre.map(v => ({ idCliente: Number(v.idCliente), idEquipo: Number(v.idEquipo), cantidad: Number(v.cantidad), monto: Number(v.monto) })),
            });
            cierreExitoso = true;
            if (puedeConsultarResumen) setGiraResumen(giraCerrar);
            setGiras(actual => actual.map(gira => gira.idGira === idGiraCerrada ? { ...gira, estado: "Cerrada" } : gira));
            setGiraDetalle(actual => actual?.idGira === idGiraCerrada ? { ...actual, estado: "Cerrada" } : actual);
            setGiraCerrar(null);
            setCierre(cierreInicial);
            setAdvertenciaCierre("");
            setConfirmarCierre({ regresos: false, boletas: false, stock: false });
            setVentasCierre([]);
            setMensaje({ tone: "success", text: "La gira se cerró correctamente." });
            const actualizadas = await listarGiras(historial);
            setGiras(actualizadas);
            setGiraDetalle(actual => actual?.idGira === idGiraCerrada
                ? actualizadas.find(gira => gira.idGira === idGiraCerrada) ?? actual
                : actual);
        } catch (error) {
            if (cierreExitoso) {
                setMensaje({ tone: "warning", text: "La gira se cerró. Actualice la página para consultar el resumen completo." });
            } else if (["REGRESOS_PENDIENTES", "BOLETAS_PENDIENTES", "VENTAS_SIN_STOCK"].includes(error.codigo)) {
                setAdvertenciaCierre(error.codigo);
                setMensaje({ tone: "warning", text: error.message });
            } else setMensaje({ tone: "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function abrirCierre(gira) {
        setMensaje(null);
        try {
            const lista = await obtenerParadas(gira.idGira);
            setParadasCierre(lista);
            setGiraCerrar(gira);
            setCierre(cierreInicial);
            setVentasCierre([]);
            setConfirmarCierre({ regresos: false, boletas: false, stock: false });
            setAdvertenciaCierre("");
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
        }
    }

    async function abrirGira(gira) {
        setMensaje(null);
        try {
            const [listaParadas, listaClientes, listaTecnicos, listaChecklist, listaEquipos, listaVentas] = await Promise.all([
                obtenerParadas(gira.idGira),
                puedeCrear ? obtenerClientes() : Promise.resolve([]),
                puedeCrear ? obtenerTecnicosGira(gira.idGira) : Promise.resolve([]),
                obtenerChecklist(gira.idGira),
                puedeCrear || esTecnico ? obtenerEquipos() : Promise.resolve([]),
                ["Coordinador técnico", "Administrador del sistema"].includes(user.role) ? obtenerVentasGira(gira.idGira) : Promise.resolve([]),
            ]);
            setTabDetalle("ruta");
            setAgregandoCliente(false);
            setParadaQuitar(null);
            setGiraDetalle(gira);
            setParadas(listaParadas);
            setClientes(listaClientes);
            setTecnicosGira(listaTecnicos);
            setChecklist(listaChecklist);
            setEquiposChecklist({});
            setConflictoChecklist(null);
            setEquiposDisponibles(listaEquipos);
            setVentasDetalle(listaVentas);
            setParadaEquipo(null);
            setEquipoManual("");
            setCoordenadas(null);
            setPropuesta(null);
            setFormalizacion({ nombre: gira.nombre, objetivo: "", idVehiculo: "", tecnicos: listaTecnicos.map(t => t.id) });
            setConfirmarFormalizacion(false);
            setCliente("");
            setTecnico(listaTecnicos.length === 1 ? String(listaTecnicos[0].id) : "");
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
        }
    }

    async function guardarEquipos(event, idParada, idEquipoManual = null) {
        event?.preventDefault();
        const responsable = paradas.find(parada => parada.idGiraCliente === idParada)?.idTecnicoResponsable;
        const idTecnico = responsable ?? Number(tecnico);
        if (!idTecnico) {
            setMensaje({ tone: "error", text: "Seleccione un técnico responsable para las boletas." });
            return;
        }
        setGuardando(true);
        try {
            await actualizarEquipos(giraDetalle.idGira, idParada, { idTecnico, idEquipoManual });
            setParadaEquipo(null);
            setEquipoManual("");
            setMensaje({ tone: "success", text: "Equipos de la parada actualizados." });
            obtenerParadas(giraDetalle.idGira).then(setParadas).catch(() =>
                setMensaje({ tone: "warning", text: "Equipos actualizados. Abrí la gira de nuevo para verlos." }));
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function formalizar(event, confirmar = false) {
        event?.preventDefault();
        setGuardando(true);
        setMensaje(null);
        try {
            await formalizarGiraExpress(giraDetalle.idGira, { ...formalizacion,
                idVehiculo: formalizacion.idVehiculo ? Number(formalizacion.idVehiculo) : null,
                confirmarTecnicosOcupados: confirmar });
            setConfirmarFormalizacion(false);
            setMensaje({ tone: "success", text: "La gira express se formalizó conservando su historial." });
            listarGiras(historial).then(lista => {
                setGiras(lista);
                setGiraDetalle(lista.find(g => g.idGira === giraDetalle.idGira) ?? null);
            }).catch(() => setMensaje({ tone: "warning", text: "La gira se formalizó. Actualice la página para verla." }));
        } catch (error) {
            setConfirmarFormalizacion(error.codigo === "TECNICO_OCUPADO");
            setMensaje({ tone: error.codigo === "TECNICO_OCUPADO" ? "warning" : "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function operarTecnico(operacion) {
        setGuardando(true);
        setMensaje(null);
        let aplicada = false;
        try {
            await operarGiraTecnico(giraDetalle.idGira, operacion);
            aplicada = true;
            setConflictoChecklist(null);
            const [listaGiras, listaParadas, listaChecklist] = await Promise.all([
                listarGiras(historial), obtenerParadas(giraDetalle.idGira), obtenerChecklist(giraDetalle.idGira),
            ]);
            setGiras(listaGiras);
            setGiraDetalle(listaGiras.find(g => g.idGira === giraDetalle.idGira) ?? giraDetalle);
            setParadas(listaParadas);
            setChecklist(listaChecklist);
            setMensaje({ tone: "success", text: {
                Iniciar: "Gira iniciada: la hora de salida quedó registrada.",
                Llegada: "Llegada registrada.",
                Regreso: "Regreso registrado. Cuando todo el equipo marque su regreso, el coordinador técnico recibirá el aviso para cerrar la gira.",
            }[operacion.operacion] ?? "Operación registrada." });
        } catch (error) {
            if (aplicada) {
                setMensaje({ tone: "warning", text: "La operación quedó registrada. Vuelva a abrir la gira para actualizar el detalle." });
            } else if (error.codigo === "EQUIPO_NO_DISPONIBLE") {
                setConflictoChecklist(operacion);
                setMensaje({ tone: "warning", text: error.message });
            } else setMensaje({ tone: "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function abrirTrabajo(equipo) {
        setGuardando(true);
        try {
            let boleta = await ticketsApi.obtener(equipo.idTicket);
            if (boleta.estado === "Asignada") boleta = await ticketsApi.operar(boleta.idTicket, "iniciar", { version: boleta.version });
            setBoletaTrabajo(boleta);
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function guardarCliente(event) {
        event.preventDefault();
        setGuardando(true);
        try {
            await agregarCliente(giraDetalle.idGira, { idCliente: Number(cliente), idTecnico: Number(tecnico), minutosEstimados: Number(duracion) });
            setPropuesta(null);
            setCliente("");
            setAgregandoCliente(false);
            setMensaje({ tone: "success", text: "Cliente agregado a la gira." });
            obtenerParadas(giraDetalle.idGira).then(setParadas).catch(() =>
                setMensaje({ tone: "warning", text: "Cliente agregado. Abrí la gira de nuevo para actualizar sus paradas." }));
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    async function moverParada(id, destino) {
        if (guardando || id === destino) return;
        const desde = paradas.findIndex(p => p.idGiraCliente === id);
        const hasta = paradas.findIndex(p => p.idGiraCliente === destino);
        if (desde < 0 || hasta < 0) return;
        const orden = [...paradas];
        orden.splice(hasta, 0, orden.splice(desde, 1)[0]);
        setGuardando(true);
        try {
            await ordenarParadas(giraDetalle.idGira, orden.map(p => p.idGiraCliente));
            setParadas(orden.map((p, i) => ({ ...p, ordenVisita: i + 1 })));
            setPropuesta(null);
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
            obtenerParadas(giraDetalle.idGira).then(setParadas).catch(() => {});
        } finally {
            setGuardando(false);
            setArrastrada(null);
        }
    }

    function sugerirOrden() {
        if (paradas.length < 2 || paradasSinUbicacion > 0) return;
        const restantes = paradas.slice(1);
        const orden = [paradas[0]];
        while (restantes.length > 0) {
            const ultima = orden[orden.length - 1];
            let cercana = 0;
            for (let indice = 1; indice < restantes.length; indice += 1)
                if (distancia(ultima, restantes[indice]) < distancia(ultima, restantes[cercana])) cercana = indice;
            orden.push(restantes.splice(cercana, 1)[0]);
        }
        setPropuesta(orden);
    }

    async function aceptarPropuesta() {
        setGuardando(true);
        try {
            await ordenarParadas(giraDetalle.idGira, propuesta.map(p => p.idGiraCliente));
            setParadas(propuesta.map((p, i) => ({ ...p, ordenVisita: i + 1 })));
            setPropuesta(null);
        } catch (error) { setMensaje({ tone: "error", text: error.message }); }
        finally { setGuardando(false); }
    }

    function editarCoordenadas(parada) {
        setCoordenadas({
            id: parada.idGiraCliente,
            latitud: String(parada.latitud ?? ""),
            longitud: String(parada.longitud ?? ""),
        });
    }

    async function guardarCoordenadas(event) {
        event.preventDefault();
        setGuardando(true);
        setMensaje(null);
        try {
            await guardarCoordenadasGira(giraDetalle.idGira, coordenadas.id, {
                latitud: Number(coordenadas.latitud), longitud: Number(coordenadas.longitud),
            });
            setCoordenadas(null);
            setPropuesta(null);
            setParadas(await obtenerParadas(giraDetalle.idGira));
        } catch (error) { setMensaje({ tone: "error", text: error.message }); }
        finally { setGuardando(false); }
    }

    async function guardarJornada(event) {
        event.preventDefault();
        setGuardando(true);
        try {
            await guardarConfiguracionGiras(Number(jornada));
            setConfigAbierta(false);
            setMensaje({ tone: "success", text: "Jornada de planificación actualizada." });
        } catch (error) { setMensaje({ tone: "error", text: error.message }); }
        finally { setGuardando(false); }
    }

    async function confirmarQuitarCliente() {
        setGuardando(true);
        try {
            await quitarCliente(giraDetalle.idGira, paradaQuitar.idGiraCliente);
            setPropuesta(null);
            setParadaQuitar(null);
            setMensaje({ tone: "success", text: "Cliente retirado de la gira." });
            obtenerParadas(giraDetalle.idGira).then(setParadas).catch(() =>
                setMensaje({ tone: "warning", text: "Cliente retirado. Abrí la gira de nuevo para actualizar sus paradas." }));
        } catch (error) {
            setMensaje({ tone: "error", text: error.message });
        } finally {
            setGuardando(false);
        }
    }

    const puedePlanificar = puedeCrear && giraDetalle?.estado === "Planificada";
    const puedeFormalizar = puedeCrear && giraDetalle?.tipo === "Express" &&
        !giraDetalle.expressFormalizada && ["Planificada", "En curso", "Cerrada"].includes(giraDetalle.estado);
    const minutosRuta = paradas.reduce((total, parada) => total + (parada.minutosEstimados ?? 0), 0);
    const excesoJornada = minutosRuta - jornada;
    const paradasSinUbicacion = paradas.filter(parada => parada.latitud == null || parada.longitud == null).length;
    const visitadas = paradas.filter(parada => parada.fechaLlegada).length;
    const checklistConfirmados = checklist.filter(item => item.confirmado).length;
    const checklistPendiente = checklist.filter(item => item.obligatorio && !item.confirmado);
    const checklistBloqueaSalida = giraDetalle?.tipo === "Instalacion" && (!checklist.length || checklistPendiente.length > 0);
    const tabsDetalle = [
        { key: "ruta", label: "Paradas" },
        ...(giraDetalle?.tipo === "Instalacion" ? [{ key: "checklist", label: "Checklist" }] : []),
        ...(giraDetalle?.estado === "Cerrada" || ventasDetalle.length ? [{ key: "cierre", label: "Cierre" }] : []),
        ...(puedeFormalizar ? [{ key: "formalizar", label: "Formalizar" }] : []),
    ];
    const tabDetalleActiva = tabsDetalle.some(tab => tab.key === tabDetalle) ? tabDetalle : "ruta";

    const paginaActual = Math.min(pagina, Math.max(1, Math.ceil(giras.length / tamano)));

    return (
        <section>
            {mensaje && !creacion && !configAbierta && !vehiculoAbierto && !giraCancelar && !giraCerrar && !giraDetalle && <Notice tone={mensaje.tone}>{mensaje.text}</Notice>}
            <section>
                <Tabs className="mt-6 mb-5" label="Vistas de giras" active={vista} onSelect={setVista} tabs={[{ key: "lista", label: "Giras registradas" }, { key: "calendario", label: "Calendario" }, { key: "reportes", label: "Reportes" }, ...(user.role === "Administrador del sistema" ? [{ key: "auditoria", label: "Auditoría" }] : [])]} />
                {(vista === "lista" || puedeCrear) && <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
                    {vista === "lista" && <label className="inline-flex items-center gap-2 text-sm" style={{ color: COLORS.muted }}>
                        <input type="checkbox" className="accent-[#5EB453]" checked={historial} onChange={e => { setHistorial(e.target.checked); setPagina(1); }} />
                        Incluir giras canceladas
                    </label>}
                    {puedeCrear && <div className="ml-auto flex flex-wrap gap-2">
                        <Button onClick={() => { setMensaje(null); setVehiculoAbierto(true); }}>Registrar vehículo</Button>
                        <Button className="inline-flex items-center gap-2" onClick={() => { setMensaje(null); setConfigAbierta(true); }}>
                            <Settings size={16} /> Jornada
                        </Button>
                        <Button className="inline-flex items-center gap-2" onClick={() => { setMensaje(null); setCreacion("express"); }}>
                            <Zap size={16} /> Gira express
                        </Button>
                        <Button variant="primary" className="inline-flex items-center gap-2" onClick={() => { setMensaje(null); setConfirmacion(false); setCreacion("programada"); }}>
                            <Plus size={16} /> Crear gira
                        </Button>
                    </div>}
                    {!puedeCrear && vista === "lista" && <p className="ml-auto text-xs" style={{ color: COLORS.muted }}>
                        Solo el Coordinador técnico, con permiso de escritura en Giras, puede crear y planificar giras.
                    </p>}
                </div>}
                {vista === "calendario" && <CalendarioGiras giras={giras} tecnicos={tecnicos} onSeleccionar={abrirGira} />}
                {vista === "reportes" && <ReportesGiras giras={giras} onSeleccionar={abrirGira} />}
                {vista === "auditoria" && user.role === "Administrador del sistema" && <AuditoriaGiras />}
                {vista === "lista" && <>
                    {/* En el teléfono: una tarjeta por gira, sin desplazamiento lateral. */}
                    <ul className="md:hidden flex flex-col gap-3">
                        {giras.length === 0 && <li className="rounded-xl px-4 py-8 text-center text-sm" style={{ border: `1px dashed ${COLORS.border}`, color: COLORS.muted }}>No hay giras registradas.</li>}
                        {giras.slice((paginaActual - 1) * tamano, paginaActual * tamano).map(gira => <li key={gira.idGira} className="rounded-xl bg-white p-4" style={{ border: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}>
                            <div className="flex items-start justify-between gap-3">
                                <div className="min-w-0">
                                    <p className="text-xs" style={{ color: COLORS.muted }}>{gira.codigo} · {gira.tipo === "Instalacion" ? "Instalación" : gira.tipo}</p>
                                    <p className="text-sm font-semibold break-words">{gira.nombre}</p>
                                </div>
                                <div className="flex flex-col items-end gap-1">
                                    <StatusBadge value={gira.estado} />
                                    {gira.atrasada && <span className="rounded-full px-2 py-0.5 text-xs font-semibold" style={{ color: COLORS.red, background: COLORS.redTint }}>Atrasada</span>}
                                </div>
                            </div>
                            <dl className="mt-2 grid grid-cols-[auto,1fr] gap-x-3 gap-y-1 text-sm">
                                <dt className="text-xs pt-0.5" style={{ color: COLORS.muted }}>Fecha</dt><dd>{formatearFechaAgenda(gira.fechaInicio)}</dd>
                                <dt className="text-xs pt-0.5" style={{ color: COLORS.muted }}>Técnicos</dt><dd className="break-words">{gira.tecnicos || "Sin asignar"}</dd>
                                {gira.estado === "Cerrada" && <><dt className="text-xs pt-0.5" style={{ color: COLORS.muted }}>Duración</dt><dd>Real {duracionReal(gira.minutosReales)} · estimada {gira.minutosEstimadosCierre ?? "—"} min</dd></>}
                            </dl>
                            <div className="mt-3 flex flex-wrap gap-2">
                                <Button className="inline-flex items-center gap-1.5" onClick={() => abrirGira(gira)}><Eye size={15} /> Ver paradas</Button>
                                {puedeConsultarResumen && gira.estado === "Cerrada" && <Button onClick={() => setGiraResumen(gira)}>Resumen</Button>}
                                {puedeCancelar && gira.estado === "Planificada" && <Button variant="danger" onClick={() => { setMensaje(null); setGiraCancelar(gira.idGira); setMotivo(""); }}>Cancelar</Button>}
                                {puedeCrear && gira.estado === "En curso" && <Button onClick={() => abrirCierre(gira)}>Cerrar gira</Button>}
                            </div>
                        </li>)}
                    </ul>
                    <div className="hidden md:block overflow-x-auto rounded-xl border" style={{ borderColor: COLORS.border }}>
                        <table className="w-full text-left text-sm" style={{ color: COLORS.charcoal }}>
                            <thead style={{ backgroundColor: COLORS.greenTint }}>
                                <tr>{["Gira", "Tipo", "Fecha programada", "Técnicos", "Estado", "Acciones"].map(columna =>
                                    <th key={columna} scope="col" className="whitespace-nowrap px-4 py-3 font-semibold">{columna}</th>
                                )}</tr>
                            </thead>
                            <tbody className="divide-y divide-[#E3E3E3] bg-white">
                                {giras.length === 0 && <tr><td colSpan={6} className="px-4 py-8 text-center" style={{ color: COLORS.muted }}>No hay giras registradas.</td></tr>}
                                {giras.slice((paginaActual - 1) * tamano, paginaActual * tamano).map(gira => <tr key={gira.idGira} className="hover:bg-[#F6FAF5]">
                                    <td className="min-w-40 px-4 py-3">
                                        <div className="font-semibold">{gira.nombre}</div>
                                        <div className="mt-0.5 text-xs" style={{ color: COLORS.muted }}>{gira.codigo}</div>
                                    </td>
                                    <td className="whitespace-nowrap px-4 py-3">
                                        {gira.tipo === "Express"
                                            ? <span className="inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-xs font-semibold" style={{ color: COLORS.red, background: COLORS.redTint }}><Zap size={12} /> Express</span>
                                            : gira.tipo === "Instalacion" ? "Instalación" : gira.tipo}
                                    </td>
                                    <td className="whitespace-nowrap px-4 py-3">{formatearFechaAgenda(gira.fechaInicio)}</td>
                                    <td className="min-w-32 px-4 py-3">{gira.tecnicos || "Sin asignar"}</td>
                                    <td className="min-w-32 px-4 py-3">
                                        <StatusBadge value={gira.estado} />
                                        {gira.atrasada && <span className="ml-1 inline-flex rounded-full px-2 py-0.5 text-xs font-semibold" style={{ color: COLORS.red, background: COLORS.redTint }} title="La fecha programada ya pasó y la gira no ha iniciado">Atrasada</span>}
                                        {gira.estado === "Cerrada" && <div className="mt-1 text-xs" style={{ color: COLORS.muted }}>
                                            Real: {duracionReal(gira.minutosReales)} · Estimada: {gira.minutosEstimadosCierre ?? "—"} min
                                            {gira.minutosReales != null && gira.minutosEstimadosCierre != null && gira.minutosReales > gira.minutosEstimadosCierre && <div className="text-amber-700">Superó el tiempo estimado</div>}
                                            {gira.boletasPendientes > 0 && <div>{gira.boletasPendientes} boletas pendientes</div>}
                                        </div>}
                                    </td>
                                    <td className="px-4 py-3">
                                        <div className="flex gap-2 whitespace-nowrap">
                                            <Button className="inline-flex items-center gap-1.5" onClick={() => abrirGira(gira)}><Eye size={15} /> Ver paradas</Button>
                                            {puedeConsultarResumen && gira.estado === "Cerrada" &&
                                                <Button onClick={() => setGiraResumen(gira)}>Resumen ejecutivo</Button>}
                                            {puedeCancelar && gira.estado === "Planificada" && <Button variant="danger" onClick={() => { setMensaje(null); setGiraCancelar(gira.idGira); setMotivo(""); }}>Cancelar gira</Button>}
                                            {puedeCrear && gira.estado === "En curso" && <Button onClick={() => abrirCierre(gira)}>Cerrar gira</Button>}
                                        </div>
                                    </td>
                                </tr>)}
                            </tbody>
                        </table>
                    </div>
                    {giras.length > 0 && <Paginacion total={giras.length} page={paginaActual} pageSize={tamano} onPageChange={setPagina} onPageSizeChange={n => { setTamano(n); setPagina(1); }} itemLabel="giras" />}
                </>}
            </section>
            {giraResumen && <ResumenEjecutivoGira key={giraResumen.idGira} gira={giraResumen} onClose={() => setGiraResumen(null)} />}
            {giraCerrar && <Modal open title={"Cierre de " + giraCerrar.codigo} width="max-w-3xl" onClose={() => !guardando && setGiraCerrar(null)}><form className="space-y-4" onSubmit={guardarCierre}>
                {mensaje && <Notice tone={mensaje.tone}>{mensaje.text}</Notice>}
                {[["observaciones", "Observaciones generales"], ["incidentes", "Incidentes"], ["atencionAdicional", "Atención adicional"]].map(([campo, etiqueta]) =>
                    <label className="block" key={campo}>{etiqueta}
                        <textarea className={inputClass} style={inputStyle} maxLength={2000} value={cierre[campo]} onChange={e => setCierre(v => ({ ...v, [campo]: e.target.value }))} />
                    </label>)}
                <Notice>
                    La salida y el regreso se toman de las horas que registraron los técnicos desde la gira
                    {giraCerrar.fechaSalidaReal ? ` (salida: ${fechaCostaRica(giraCerrar.fechaSalidaReal)})` : ""}; no hace falta volver a ingresarlas.
                    Solo si algún técnico no marcó su regreso, el sistema le pedirá la hora como excepción.
                </Notice>
                {advertenciaCierre === "REGRESOS_PENDIENTES" && <FieldLabel label="Hora de regreso del equipo, hora de Costa Rica (si la deja vacía, se usa la hora del cierre)">
                    <input className={inputClass} style={inputStyle} type="datetime-local" value={cierre.regresoManual} onChange={e => setCierre(v => ({ ...v, regresoManual: e.target.value }))} />
                </FieldLabel>}
                <fieldset className="space-y-3"><legend className="font-medium">Ventas realizadas durante la gira</legend>
                    {ventasCierre.map((venta, indice) => <div key={indice} className="rounded-lg border border-gray-200 p-3 space-y-2">
                        <FieldLabel label="Cliente">
                            <select className={inputClass} style={inputStyle} required value={venta.idCliente} onChange={e => { setVentasCierre(actual => actual.map((v, i) => i === indice ? { ...v, idCliente: e.target.value } : v)); setConfirmarCierre({ regresos: false, boletas: false, stock: false }); setAdvertenciaCierre(""); }}>
                                <option value="">Seleccionar cliente</option>{paradasCierre.map(p => <option key={p.idCliente} value={p.idCliente}>{p.cliente}</option>)}
                            </select>
                        </FieldLabel>
                        <FieldLabel label="Equipo">
                            <select className={inputClass} style={inputStyle} required value={venta.idEquipo} onChange={e => { setVentasCierre(actual => actual.map((v, i) => i === indice ? { ...v, idEquipo: e.target.value } : v)); setConfirmarCierre({ regresos: false, boletas: false, stock: false }); setAdvertenciaCierre(""); }}>
                                <option value="">Seleccionar equipo</option>{equiposDisponibles.map(equipo => <option key={equipo.id} value={equipo.id}>{equipo.nombre}</option>)}
                            </select>
                        </FieldLabel>
                        <FieldLabel label="Cantidad">
                            <input className={inputClass} style={inputStyle} type="number" min="1" step="1" required value={venta.cantidad} onChange={e => { setVentasCierre(actual => actual.map((v, i) => i === indice ? { ...v, cantidad: e.target.value } : v)); setConfirmarCierre({ regresos: false, boletas: false, stock: false }); setAdvertenciaCierre(""); }} />
                        </FieldLabel>
                        <FieldLabel label="Monto total en colones">
                            <input className={inputClass} style={inputStyle} type="number" min="0.01" step="0.01" required value={venta.monto} onChange={e => { setVentasCierre(actual => actual.map((v, i) => i === indice ? { ...v, monto: e.target.value } : v)); setConfirmarCierre({ regresos: false, boletas: false, stock: false }); setAdvertenciaCierre(""); }} />
                        </FieldLabel>
                        <Button onClick={() => { setVentasCierre(actual => actual.filter((_, i) => i !== indice)); setConfirmarCierre({ regresos: false, boletas: false, stock: false }); setAdvertenciaCierre(""); }}>Quitar venta</Button>
                    </div>)}
                    <Button onClick={() => { setVentasCierre(actual => [...actual, { idCliente: "", idEquipo: "", cantidad: "1", monto: "" }]); setConfirmarCierre({ regresos: false, boletas: false, stock: false }); setAdvertenciaCierre(""); }}>Agregar venta</Button>
                </fieldset>
                {(advertenciaCierre === "BOLETAS_PENDIENTES" || confirmarCierre.boletas) && <FieldLabel label="Motivo para cerrar con boletas abiertas (obligatorio)">
                    <textarea className={inputClass} style={inputStyle} required minLength={MIN_MOTIVO_BOLETAS} maxLength={500}
                        placeholder="Ej.: el repuesto no llegó; la boleta queda en seguimiento en el taller."
                        value={cierre.motivoBoletasAbiertas} onChange={e => setCierre(v => ({ ...v, motivoBoletasAbiertas: e.target.value }))} />
                </FieldLabel>}
                {advertenciaCierre === "REGRESOS_PENDIENTES" && <FieldLabel label="Constancia de la excepción">
                    <textarea className={inputClass} style={inputStyle} required maxLength={500} value={cierre.excepcionRegreso} onChange={e => setCierre(v => ({ ...v, excepcionRegreso: e.target.value }))} />
                </FieldLabel>}
                <div className="flex flex-wrap gap-2">
                    {!advertenciaCierre && <Button type="submit" variant="primary" disabled={guardando}>
                        {guardando ? "Procesando cierre…" : "Confirmar cierre"}
                    </Button>}
                    {advertenciaCierre && <Button type="button" variant="primary" disabled={guardando || (advertenciaCierre === "REGRESOS_PENDIENTES" && !cierre.excepcionRegreso.trim())
                        || (advertenciaCierre === "BOLETAS_PENDIENTES" && cierre.motivoBoletasAbiertas.trim().length < MIN_MOTIVO_BOLETAS)}
                        onClick={() => {
                            const clave = advertenciaCierre === "REGRESOS_PENDIENTES" ? "regresos" : advertenciaCierre === "VENTAS_SIN_STOCK" ? "stock" : "boletas";
                            const confirmaciones = { ...confirmarCierre, [clave]: true };
                            setConfirmarCierre(confirmaciones);
                            setAdvertenciaCierre("");
                            guardarCierre(null, confirmaciones);
                        }}>Continuar con la advertencia</Button>}
                    <Button onClick={() => { setGiraCerrar(null); setAdvertenciaCierre(""); }}>Volver</Button>
                </div>
            </form></Modal>}
            {giraDetalle && <Modal open title={giraDetalle.nombre}
                subtitle={[giraDetalle.codigo, giraDetalle.tipo === "Instalacion" ? "Instalación" : giraDetalle.tipo].join(" · ")}
                icon={Route} headerExtra={<StatusBadge value={giraDetalle.estado} />}
                tabs={tabsDetalle} activeTab={tabDetalleActiva} onTabChange={setTabDetalle}
                width="max-w-5xl" onClose={() => !guardando && setGiraDetalle(null)}>
                {mensaje && <Notice tone={mensaje.tone}>{mensaje.text}</Notice>}
                {giraDetalle.nombreSitioInstalacion && <section className="mb-4 space-y-1 rounded-xl border border-gray-200 bg-[#F6FAF5] p-4 text-sm">
                    <h3 className="font-semibold">Sitio de instalación · {giraDetalle.nombreSitioInstalacion}</h3>
                    <p>Latitud {giraDetalle.latitudSitioInstalacion} · Longitud {giraDetalle.longitudSitioInstalacion}
                        {" · "}{giraDetalle.propiedadRadifaxSitio ? "Terreno de Radifax" : "Terreno de un tercero"}</p>
                    {giraDetalle.referenciaAnalisisSitio && <p className="break-words">Análisis favorable · {giraDetalle.referenciaAnalisisSitio}</p>}
                    {giraDetalle.idGiraPreviaSitio && <p>Instalación previa · {giraDetalle.codigoGiraPreviaSitio}</p>}
                    {giraDetalle.idEquipoPrevioSitio && <p>Instalación previa · Ficha de repetidora {giraDetalle.idEquipoPrevioSitio}</p>}
                </section>}
                {tabDetalleActiva === "cierre" && giraDetalle.estado === "Cerrada" && <div className="space-y-2 rounded-xl border border-gray-200 p-4 text-sm">
                    <h3 className="font-medium">Resumen de cierre</h3>
                    <p>Salida: {fechaCostaRica(giraDetalle.fechaSalidaReal)} {giraDetalle.salidaIngresadaManual && "(registrada manualmente)"}</p>
                    <p>Regreso: {fechaCostaRica(giraDetalle.fechaRegresoReal)} {giraDetalle.regresoIngresadoManual && "(registrado manualmente)"}</p>
                    <p>Duración real: {duracionReal(giraDetalle.minutosReales)} · Estimada: {giraDetalle.minutosEstimadosCierre ?? "—"} min</p>
                    {giraDetalle.motivoBoletasAbiertas && <p>Cerrada con boletas pendientes. Motivo: {giraDetalle.motivoBoletasAbiertas}</p>}
                    {giraDetalle.observacionesCierre && <p>Observaciones: {giraDetalle.observacionesCierre}</p>}
                    {giraDetalle.incidentesCierre && <p>Incidentes: {giraDetalle.incidentesCierre}</p>}
                    {giraDetalle.atencionAdicional && <p>Atención adicional: {giraDetalle.atencionAdicional}</p>}
                    {giraDetalle.excepcionRegreso && <p>Excepción de regreso: {giraDetalle.excepcionRegreso}</p>}
                </div>}
                {tabDetalleActiva === "cierre" && ventasDetalle.length > 0 && <div className="mt-4 space-y-2 rounded-xl border border-gray-200 p-4">
                    <h3 className="font-medium">Ventas registradas</h3>
                    {ventasDetalle.map(venta => <p className="text-sm" key={venta.idGiraVenta}>{venta.cliente} · {venta.equipo} · {venta.cantidad} · ₡{venta.monto.toLocaleString("es-CR")} · {venta.estado}</p>)}
                </div>}
                {tabDetalleActiva === "checklist" && <section className="space-y-4">
                    <div className="flex flex-wrap items-center justify-between gap-2"><h3 className="font-semibold">Checklist de instalación</h3><p className="text-sm text-gray-600">{checklistConfirmados} de {checklist.length} confirmados</p></div>
                    {checklist.length === 0 && <p className="text-sm text-gray-600">No hay elementos registrados.</p>}
                    <div className="grid gap-3 sm:grid-cols-2">{checklist.map(item => <div key={item.item} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-gray-200 p-3">
                        <span className="text-sm font-medium">{item.item}</span><StatusBadge value={item.confirmado ? "Confirmado" : "Pendiente"} />
                        {esTecnico && !item.confirmado && giraDetalle.estado === "Planificada" &&
                            <select className="rounded-lg border border-gray-300 px-2 py-1" aria-label={`Equipo para ${item.item}`}
                                value={equiposChecklist[item.item] ?? ""} onChange={e => { setEquiposChecklist(v => ({ ...v, [item.item]: e.target.value })); setConflictoChecklist(null); }}>
                                <option value="">Sin equipo específico</option>
                                {equiposDisponibles.map(equipo => <option key={equipo.id} value={equipo.id}>{equipo.nombre}</option>)}
                            </select>}
                        {esTecnico && !item.confirmado && giraDetalle.estado === "Planificada" &&
                            <Button disabled={guardando} onClick={() => operarTecnico({ operacion: "Checklist", item: item.item, idEquipo: equiposChecklist[item.item] ? Number(equiposChecklist[item.item]) : null })}>Confirmar carga</Button>}
                    </div>)}</div>
                    {conflictoChecklist && <Button className="mt-2" disabled={guardando} onClick={() => operarTecnico({ ...conflictoChecklist, confirmarConflicto: true })}>Confirmar carga con advertencia</Button>}
                </section>}
                {tabDetalleActiva === "ruta" && <section className="space-y-4">
                <div className="grid grid-cols-3 divide-x divide-[#D6E8D2] rounded-xl bg-[#F6FAF5] py-3 text-center">
                    <div className="px-2"><div className="text-lg font-semibold">{visitadas}/{paradas.length}</div><div className="text-xs text-gray-600">Paradas visitadas</div></div>
                    <div className="px-2"><div className="text-lg font-semibold">{giraDetalle.boletasCerradas ?? 0}/{giraDetalle.boletasTotales ?? 0}</div><div className="text-xs text-gray-600">Boletas cerradas</div></div>
                    <div className="px-2">
                        <div className="text-lg font-semibold">{minutosRuta} min</div>
                        <div className="text-xs text-gray-600">Duración estimada</div>
                        {puedePlanificar && excesoJornada > 0 &&
                            <p className="mt-1 text-xs text-amber-800" title="Divida la gira en más de un día o reduzca la cantidad de clientes.">{excesoJornada} min sobre la jornada de {jornada} min</p>}
                    </div>
                </div>
                <div className="flex flex-wrap items-center justify-between gap-3">
                    <h3 className="font-semibold">Orden de visita</h3>
                    <div className="flex flex-wrap gap-2">
                        {esTecnico && giraDetalle.estado === "Planificada" && !checklistBloqueaSalida &&
                            <Button variant="primary" disabled={guardando} onClick={() => operarTecnico({ operacion: "Iniciar" })}>Iniciar gira</Button>}
                        {esTecnico && giraDetalle.estado === "Planificada" && checklistBloqueaSalida &&
                            <Button onClick={() => setTabDetalle("checklist")}>Ver checklist pendiente</Button>}
                        {esTecnico && giraDetalle.estado === "En curso" &&
                            <Button disabled={guardando} onClick={() => operarTecnico({ operacion: "Regreso" })}>Registrar regreso</Button>}
                        {puedePlanificar && paradas.length > 1 && <Button disabled={guardando || paradasSinUbicacion > 0} onClick={sugerirOrden}>Sugerir orden</Button>}
                        {puedePlanificar && !agregandoCliente &&
                            <Button variant="primary" className="inline-flex items-center gap-2" onClick={() => setAgregandoCliente(true)}><Plus size={16} /> Agregar cliente</Button>}
                    </div>
                </div>
                {esTecnico && giraDetalle.estado === "Planificada" && checklistBloqueaSalida &&
                    <p className="text-sm text-gray-600">
                        {checklist.length ? "Pendientes para iniciar: " + checklistPendiente.map(item => item.item).join(", ") + "." : "El checklist de instalación debe estar registrado antes de iniciar."}
                    </p>}
                {puedePlanificar && paradas.length > 1 && paradasSinUbicacion > 0 &&
                    <p className="text-sm text-gray-600">
                        Para sugerir el orden por cercanía, falta guardar la latitud y longitud de {paradasSinUbicacion} {paradasSinUbicacion === 1 ? "parada" : "paradas"}. Puede usar las flechas para ordenarlas mientras tanto.
                    </p>}
                {puedePlanificar && agregandoCliente && <form className="space-y-4 rounded-xl border border-[#D6E8D2] bg-[#F6FAF5] p-4" onSubmit={guardarCliente}>
                    <h3 className="font-semibold">Nueva parada</h3>
                    <div className="grid gap-3 sm:grid-cols-3">
                    <FieldLabel label="Cliente">
                        <select className={inputClass} style={inputStyle} required value={cliente} onChange={e => setCliente(e.target.value)}>
                            <option value="">Seleccionar cliente</option>
                            {clientes.map(c => <option key={c.id} value={c.id}>{c.nombre}</option>)}
                        </select>
                    </FieldLabel>
                    <FieldLabel label="Técnico responsable">
                        <select className={inputClass} style={inputStyle} required value={tecnico} onChange={e => setTecnico(e.target.value)}>
                            <option value="">Seleccionar técnico</option>
                            {tecnicosGira.map(t => <option key={t.id} value={t.id}>{t.nombre}</option>)}
                        </select>
                    </FieldLabel>
                    <FieldLabel label="Duración estimada en minutos">
                        <input className={inputClass} style={inputStyle} type="number" min="0" max="10080" required value={duracion} onChange={e => setDuracion(e.target.value)} />
                    </FieldLabel>
                    </div>
                    <div className="flex flex-wrap justify-end gap-2">
                        <Button disabled={guardando} onClick={() => setAgregandoCliente(false)}>Volver</Button>
                        <Button variant="primary" type="submit" disabled={guardando}>Agregar cliente</Button>
                    </div>
                </form>}
                {propuesta && <div className="mt-2 rounded-lg border border-gray-200 p-3">
                    <p className="text-sm">Orden sugerido: {propuesta.map(p => p.cliente).join(" → ")}</p>
                    <Button className="mt-2" disabled={guardando} onClick={aceptarPropuesta}>Aceptar orden</Button>
                    <Button className="mt-2" onClick={() => setPropuesta(null)}>Descartar</Button>
                </div>}
                {paradas.length === 0 && <p className="rounded-xl border border-dashed border-gray-200 p-6 text-center text-sm text-gray-600">Esta gira aún no tiene clientes.</p>}
                {paradas.map((parada, indice) => <article key={parada.idGiraCliente} className="space-y-3 rounded-xl border border-gray-200 bg-white p-4"
                    draggable={puedeCrear && giraDetalle.estado === "Planificada"}
                    onDragStart={() => setArrastrada(parada.idGiraCliente)}
                    onDragOver={e => e.preventDefault()}
                    onDrop={e => { e.preventDefault(); if (arrastrada !== null) moverParada(arrastrada, parada.idGiraCliente); }}>
                    <div className="flex flex-wrap items-start justify-between gap-3">
                        <div className="flex min-w-0 items-start gap-3">
                            <span className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-[#EAF6E8] text-sm font-semibold text-[#366D2E]">{parada.ordenVisita ?? indice + 1}</span>
                            <div className="min-w-0">
                                <h4 className="break-words font-semibold">{parada.cliente}</h4>
                                <p className="mt-1 flex items-start gap-1.5 text-sm text-gray-600">
                                    <MapPin size={14} className="mt-0.5 shrink-0" aria-hidden="true" />
                                    {parada.direccion?.trim() || (parada.latitud != null && parada.longitud != null ? "Ubicación registrada" : "Ubicación sin registrar")}
                                </p>
                                {parada.latitud != null && parada.longitud != null &&
                                    <p className="mt-1 text-xs text-gray-600">Latitud {parada.latitud} · Longitud {parada.longitud}</p>}
                                {puedePlanificar && (parada.latitud == null || parada.longitud == null) &&
                                    <Button variant="ghost" className="mt-1 !px-0 !py-1" onClick={() => editarCoordenadas(parada)}>Agregar ubicación</Button>}
                            </div>
                        </div>
                        <div className="flex items-center gap-2">
                            <span className="whitespace-nowrap rounded-full bg-gray-100 px-2.5 py-1 text-xs">{parada.minutosEstimados ?? 0} min</span>
                            {puedePlanificar && paradas.length > 1 && <>
                                <Button className="!p-2" aria-label={"Subir a " + parada.cliente} disabled={guardando || indice === 0} onClick={() => moverParada(parada.idGiraCliente, paradas[indice - 1].idGiraCliente)}><ArrowUp size={15} /></Button>
                                <Button className="!p-2" aria-label={"Bajar a " + parada.cliente} disabled={guardando || indice === paradas.length - 1} onClick={() => moverParada(parada.idGiraCliente, paradas[indice + 1].idGiraCliente)}><ArrowDown size={15} /></Button>
                            </>}
                        </div>
                    </div>
                    {esTecnico && giraDetalle.estado === "En curso" && !parada.fechaLlegada &&
                        <Button className="mt-2" disabled={guardando} onClick={() => operarTecnico({ operacion: "Llegada", idGiraCliente: parada.idGiraCliente })}>Marcar llegada</Button>}
                    {parada.fechaLlegada && <p className="text-sm text-gray-600">Llegada: {fechaCostaRica(parada.fechaLlegada)}</p>}
                    {parada.idTicketExpress && <p className="text-sm mt-1">Boleta express {parada.numeroBoletaExpress} · {parada.estadoBoletaExpress}
                        {esTecnico && parada.fechaLlegada && parada.tecnicoBoletaExpress === user.idUsuario && ["Asignada", "En proceso"].includes(parada.estadoBoletaExpress) &&
                            <Button disabled={guardando} onClick={() => abrirTrabajo({ idTicket: parada.idTicketExpress })}>Trabajo y cierre</Button>}
                    </p>}
                    {parada.equipos.length === 0 ? <p className="text-sm mt-1">No hay equipos precargados para este cliente.</p> :
                        <ul className="divide-y divide-gray-200 rounded-lg bg-[#F6FAF5] px-3 text-sm">{parada.equipos.map(equipo => <li key={equipo.idEquipo} className="flex flex-wrap items-center justify-between gap-2 py-2.5">
                            <div><p className="font-medium">{equipo.modelo}</p><p className="text-xs text-gray-600">{equipo.numeroSerie} · {equipo.idTicketExistente ? "Boleta abierta existente" : "Boleta"} {equipo.numeroBoleta ?? "—"}</p></div><StatusBadge value={equipo.estado ?? "Pendiente"} />
                            {equipo.idTicketExistente && user.permisos?.some(p => p.idModulo === 2 && p.lectura) &&
                                <Button onClick={() => onNavigate?.({ moduleId: "tickets", id: equipo.idTicketExistente })}>Ver boleta existente</Button>}
                            {esTecnico && parada.fechaLlegada && equipo.idTicket && equipo.idTecnicoAsignado === user.idUsuario && ["Asignada", "En proceso"].includes(equipo.estado) &&
                                <Button disabled={guardando} onClick={() => abrirTrabajo(equipo)}>Trabajo y cierre</Button>}
                        </li>)}</ul>}
                    {puedePlanificar && <details className="rounded-lg border border-gray-200">
                        <summary className="flex cursor-pointer list-none items-center justify-between rounded-lg px-3 py-2 text-sm font-medium focus-visible:outline focus-visible:outline-[#5EB453] [&::-webkit-details-marker]:hidden">
                            Gestionar parada <ChevronDown size={15} aria-hidden="true" />
                        </summary>
                        <div className="space-y-3 border-t border-gray-200 p-3">
                            {parada.idTecnicoResponsable ? <p className="text-sm text-gray-600">
                                Técnico responsable: {tecnicosGira.find(t => t.id === parada.idTecnicoResponsable)?.nombre ?? "Asignado"}
                            </p> : <div className="max-w-sm"><FieldLabel label="Técnico para nuevas boletas">
                                <select className={inputClass} style={inputStyle} value={tecnico} onChange={e => setTecnico(e.target.value)}>
                                    <option value="">Seleccionar técnico</option>
                                    {tecnicosGira.map(t => <option key={t.id} value={t.id}>{t.nombre}</option>)}
                                </select>
                            </FieldLabel></div>}
                            <div className="flex flex-wrap gap-2">
                        <Button disabled={guardando} variant="danger" onClick={() => setParadaQuitar(parada)}>Quitar cliente</Button>
                        <Button disabled={guardando} onClick={() => guardarEquipos(null, parada.idGiraCliente)}>Actualizar equipos del contrato</Button>
                        <Button disabled={guardando} onClick={() => { setParadaEquipo(parada.idGiraCliente); setEquipoManual(""); }}>Agregar equipo</Button>
                        <Button disabled={guardando} onClick={() => editarCoordenadas(parada)}>Coordenadas</Button>
                    </div></div></details>}
                    {paradaEquipo === parada.idGiraCliente && <form className="flex flex-wrap items-end gap-2 rounded-lg bg-[#F6FAF5] p-3" onSubmit={e => guardarEquipos(e, parada.idGiraCliente, Number(equipoManual))}>
                        <select aria-label="Equipo que se agregará a la parada" className={inputClass} style={inputStyle} required value={equipoManual} onChange={e => setEquipoManual(e.target.value)}>
                            <option value="">Seleccionar equipo</option>
                            {equiposDisponibles.map(equipo => <option key={equipo.id} value={equipo.id}>{equipo.nombre}</option>)}
                        </select>
                        <Button type="submit" variant="primary" disabled={guardando}>Agregar</Button>
                        <Button onClick={() => setParadaEquipo(null)}>Volver</Button>
                    </form>}
                    {coordenadas?.id === parada.idGiraCliente && <form className="mt-2 flex flex-wrap gap-2" onSubmit={guardarCoordenadas}>
                        <label>Latitud <input className={inputClass} style={inputStyle} type="number" step="0.000001" min="-90" max="90" required value={coordenadas.latitud} onChange={e => setCoordenadas(v => ({ ...v, latitud: e.target.value }))} /></label>
                        <label>Longitud <input className={inputClass} style={inputStyle} type="number" step="0.000001" min="-180" max="180" required value={coordenadas.longitud} onChange={e => setCoordenadas(v => ({ ...v, longitud: e.target.value }))} /></label>
                        <Button type="submit" variant="primary" disabled={guardando}>Guardar coordenadas</Button>
                        <Button onClick={() => setCoordenadas(null)}>Volver</Button>
                    </form>}
                {paradaQuitar?.idGiraCliente === parada.idGiraCliente && <div className="rounded-lg border border-red-100 bg-red-50 p-3 text-sm">
                    <p>¿Retirar a {paradaQuitar.cliente}? Las boletas generadas para esta parada se cancelarán.</p>
                    <div className="flex gap-2 mt-2">
                        <Button variant="danger" disabled={guardando} onClick={confirmarQuitarCliente}>Confirmar</Button>
                        <Button onClick={() => setParadaQuitar(null)}>Volver</Button>
                    </div>
                </div>}
                </article>)}
                </section>}
                {tabDetalleActiva === "formalizar" && puedeFormalizar &&
                    <form className="space-y-3 mt-5" onSubmit={formalizar}>
                        <h3 className="font-medium">Formalizar gira express</h3>
                        <FieldLabel label="Nombre o código">
                            <input className={inputClass} style={inputStyle} required maxLength={150} value={formalizacion.nombre} onChange={e => { setFormalizacion(v => ({ ...v, nombre: e.target.value })); setConfirmarFormalizacion(false); }} />
                        </FieldLabel>
                        <FieldLabel label="Objetivo">
                            <textarea className={inputClass} style={inputStyle} required maxLength={1000} value={formalizacion.objetivo} onChange={e => { setFormalizacion(v => ({ ...v, objetivo: e.target.value })); setConfirmarFormalizacion(false); }} />
                        </FieldLabel>
                        <fieldset><legend className="mb-2 text-xs font-semibold uppercase tracking-wide" style={{ color: COLORS.muted }}>Técnicos asignados</legend>
                            {tecnicos.map(t => <label key={t.id} className="flex gap-2 mt-2">
                                <input type="checkbox" checked={formalizacion.tecnicos.includes(t.id)}
                                    disabled={giraDetalle.estado === "Cerrada" || tecnicosGira.some(original => original.id === t.id)}
                                    onChange={e => { setFormalizacion(v => ({ ...v, tecnicos: e.target.checked ? [...v.tecnicos, t.id] : v.tecnicos.filter(id => id !== t.id) })); setConfirmarFormalizacion(false); }} />
                                {t.nombre}
                            </label>)}
                        </fieldset>
                        <FieldLabel label="Vehículo opcional">
                            <select className={inputClass} style={inputStyle} value={formalizacion.idVehiculo} onChange={e => { setFormalizacion(v => ({ ...v, idVehiculo: e.target.value })); setConfirmarFormalizacion(false); }}>
                                <option value="">Sin vehículo</option>
                                {vehiculos.map(v => <option key={v.id} value={v.id}>{v.nombre}</option>)}
                            </select>
                        </FieldLabel>
                        <div className="flex flex-wrap gap-2">
                            <Button type="submit" variant="primary" disabled={guardando}>Formalizar</Button>
                            {confirmarFormalizacion && <Button disabled={guardando} onClick={() => formalizar(null, true)}>Confirmar asignación</Button>}
                        </div>
                    </form>}
            </Modal>}
            {boletaTrabajo && <TrabajoTicketModal boleta={boletaTrabajo} onClose={() => setBoletaTrabajo(null)} onSaved={() => {
                const idGira = giraDetalle.idGira;
                Promise.all([obtenerParadas(idGira), listarGiras(historial)])
                    .then(([paradasActualizadas, girasActualizadas]) => {
                        setParadas(paradasActualizadas);
                        setGiras(girasActualizadas);
                        setGiraDetalle(actual => actual?.idGira === idGira
                            ? girasActualizadas.find(gira => gira.idGira === idGira) ?? actual
                            : actual);
                    })
                    .catch(() => setMensaje({
                        tone: "warning",
                        text: "La boleta se guardó. Vuelva a abrir la gira para actualizar sus datos.",
                    }));
            }} />}
            {giraCancelar && <Modal open title={"Cancelar " + (giras.find((g) => g.idGira === giraCancelar)?.codigo ?? "la gira")} tone="danger" onClose={() => !guardando && setGiraCancelar(null)}><form className="space-y-4" onSubmit={cancelar}>
                {mensaje && <Notice tone={mensaje.tone}>{mensaje.text}</Notice>}
                <FieldLabel label="Motivo">
                    <textarea className={inputClass} style={inputStyle} required maxLength={500} value={motivo} onChange={e => setMotivo(e.target.value)} />
                </FieldLabel>
                <div className="flex gap-3">
                    <Button type="submit" variant="danger" disabled={guardando}>Confirmar cancelación</Button>
                    <Button onClick={() => setGiraCancelar(null)}>Volver</Button>
                </div>
            </form></Modal>}
            {vehiculoAbierto && <Modal open title="Registrar vehículo" onClose={() => !guardando && setVehiculoAbierto(false)}>
                <form className="space-y-4" onSubmit={async event => {
                    event.preventDefault();
                    setMensaje(null);
                    setGuardando(true);
                    let registrado = false;
                    try {
                        await crearVehiculoGira(vehiculoNuevo);
                        registrado = true;
                        const lista = await obtenerVehiculos();
                        setVehiculos(lista);
                        setVehiculoNuevo({ placa: "", descripcion: "" });
                        setVehiculoAbierto(false);
                        setMensaje({ tone: "success", text: "Vehículo registrado." });
                    } catch (error) {
                        setMensaje({ tone: registrado ? "warning" : "error", text: registrado
                            ? "El vehículo se registró. Cierre esta ventana y recargue la página para seleccionarlo."
                            : error.message });
                    } finally { setGuardando(false); }
                }}>
                    {mensaje && <Notice tone={mensaje.tone}>{mensaje.text}</Notice>}
                    <FieldLabel label="Placa"><input className={inputClass} style={inputStyle} required maxLength={20} value={vehiculoNuevo.placa} onChange={e => setVehiculoNuevo(v => ({ ...v, placa: e.target.value }))} /></FieldLabel>
                    <FieldLabel label="Descripción opcional"><input className={inputClass} style={inputStyle} maxLength={100} value={vehiculoNuevo.descripcion} onChange={e => setVehiculoNuevo(v => ({ ...v, descripcion: e.target.value }))} /></FieldLabel>
                    <div className="flex justify-end gap-2"><Button disabled={guardando} onClick={() => setVehiculoAbierto(false)}>Volver</Button><Button type="submit" variant="primary" disabled={guardando || mensaje?.tone === "warning"}>Registrar</Button></div>
                </form>
            </Modal>}
            {puedeCrear && creacion === "programada" && <Modal open onClose={() => !guardando && setCreacion(null)} title="Crear gira" subtitle="Planifique una salida del equipo técnico" icon={Plus} width="max-w-3xl"><form className="space-y-4" onSubmit={e => { e.preventDefault(); guardar(); }}>
                {mensaje && <Notice tone={mensaje.tone}>{mensaje.text}</Notice>}
                <FieldLabel label="Nombre o código *">
                    <input className={inputClass} style={inputStyle} required maxLength={150} value={form.nombre} onChange={e => cambiar("nombre", e.target.value)} />
                </FieldLabel>
                <FieldLabel label="Tipo de gira *">
                    <select className={inputClass} style={inputStyle} value={form.tipo} onChange={e => cambiar("tipo", e.target.value)}>
                        <option value="Programada">Mantenimiento programado</option>
                        <option value="Instalacion">Instalación de repetidora</option>
                    </select>
                </FieldLabel>
                {form.tipo === "Instalacion" && <SitioInstalacionForm sitio={sitioInstalacion} guardando={guardando}
                    onChange={sitio => { setSitioInstalacion(sitio); setConfirmacion(false); setMensaje(null); }} />}
                <FieldLabel label="Fecha y hora programadas *">
                    <input className={inputClass} style={inputStyle} type="datetime-local" required value={form.fechaInicio} onChange={e => cambiar("fechaInicio", e.target.value)} />
                </FieldLabel>
                <fieldset>
                    <legend className="mb-2 text-xs font-semibold uppercase tracking-wide" style={{ color: COLORS.muted }}>Técnicos asignados *</legend>
                    {tecnicos.length === 0 && <p className="text-sm text-gray-500">No hay técnicos disponibles en el catálogo.</p>}
                    {tecnicos.map(t => <label key={t.id} className="flex gap-2 mt-2">
                        <input type="checkbox" className="accent-[#5EB453]" checked={form.tecnicos.includes(t.id)} onChange={e => cambiar("tecnicos", e.target.checked ? [...form.tecnicos, t.id] : form.tecnicos.filter(id => id !== t.id))} />
                        {t.nombre}
                    </label>)}
                </fieldset>
                <FieldLabel label="Vehículo (opcional)">
                    <select className={inputClass} style={inputStyle} value={form.idVehiculo} onChange={e => cambiar("idVehiculo", e.target.value)}>
                        <option value="">Sin vehículo</option>
                        {vehiculos.map(v => <option key={v.id} value={v.id}>{v.nombre}</option>)}
                    </select>
                </FieldLabel>
                <FieldLabel label="Objetivo *">
                    <textarea className={inputClass} style={inputStyle} required maxLength={1000} value={form.objetivo} onChange={e => cambiar("objetivo", e.target.value)} />
                </FieldLabel>
                <div className="flex gap-3">
                    <Button type="submit" variant="primary" disabled={guardando || (form.tipo === "Instalacion" && !sitioListoParaPlanificar(sitioInstalacion))}>Crear gira</Button>
                    {confirmacion && <Button disabled={guardando} onClick={() => guardar(true)}>Confirmar asignación</Button>}
                </div>
            </form></Modal>}
            {puedeCrear && creacion === "express" && <Modal open onClose={() => !guardando && setCreacion(null)} title="Registrar gira express" subtitle="Atención de una emergencia" icon={Plus} width="max-w-3xl"><form className="space-y-4" onSubmit={guardarExpress}>
                {mensaje && <Notice tone={mensaje.tone}>{mensaje.text}</Notice>}
                <FieldLabel label="Cliente *">
                    <select className={inputClass} style={inputStyle} required value={express.idCliente} onChange={e => setExpress(v => ({ ...v, idCliente: e.target.value }))}>
                        <option value="">Seleccionar cliente</option>
                        {clientes.map(c => <option key={c.id} value={c.id}>{c.nombre}</option>)}
                    </select>
                </FieldLabel>
                <FieldLabel label="Técnico asignado *">
                    <select className={inputClass} style={inputStyle} required value={express.idTecnico} onChange={e => setExpress(v => ({ ...v, idTecnico: e.target.value }))}>
                        <option value="">Seleccionar técnico</option>
                        {tecnicos.map(t => <option key={t.id} value={t.id}>{t.nombre}</option>)}
                    </select>
                </FieldLabel>
                <FieldLabel label="Motivo de la emergencia *">
                    <textarea className={inputClass} style={inputStyle} required maxLength={500} value={express.motivo} onChange={e => setExpress(v => ({ ...v, motivo: e.target.value }))} />
                </FieldLabel>
                <div className="flex flex-wrap justify-end gap-2 border-t border-gray-200 pt-4"><Button disabled={guardando} onClick={() => setCreacion(null)}>Volver</Button><Button type="submit" variant="primary" disabled={guardando}>Crear gira express</Button></div>
            </form></Modal>}
            {puedeCrear && configAbierta && <Modal open title="Jornada de planificación" icon={Settings} onClose={() => !guardando && setConfigAbierta(false)}>
                <form className="space-y-4" onSubmit={guardarJornada}>
                    {mensaje && <Notice tone={mensaje.tone}>{mensaje.text}</Notice>}
                    <FieldLabel label="Duración de la jornada en minutos">
                        <input className={inputClass} style={inputStyle} type="number" min="1" max="1440" required value={jornada} onChange={e => setJornada(e.target.value)} />
                    </FieldLabel>
                    <div className="flex justify-end gap-2 border-t border-gray-200 pt-4">
                        <Button disabled={guardando} onClick={() => setConfigAbierta(false)}>Volver</Button>
                        <Button type="submit" variant="primary" disabled={guardando}>Guardar jornada</Button>
                    </div>
                </form>
            </Modal>}
        </section>
    );
}
