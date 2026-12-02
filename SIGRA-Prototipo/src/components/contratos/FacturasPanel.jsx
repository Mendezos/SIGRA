import { useEffect, useMemo, useState } from "react";
import { Download, Eye, MoreHorizontal, Plus, Trash2 } from "lucide-react";
import Modal from "../Modal";
import StatusBadge from "../StatusBadge";
import { Button, FieldLabel, Notice, Paginacion } from "../ui";
import { COLORS } from "../uiTheme";
import {
    cambiarEstadoCobro,
    listarFacturas,
    registrarFactura,
} from "../../services/facturasService";
import { pdfFactura } from "../../services/facturasService";
import { guardarArchivo } from "../../services/inicioService";
import { Hoja, Partes, Resumen, Totales } from "./Documento";
import { listarClientes } from "../../services/crmClientesService";
import { listarVentasGiras } from "../../services/girasService";

function fechaLocal() {
    const ahora = new Date();
    return `${ahora.getFullYear()}-${String(ahora.getMonth() + 1).padStart(2, "0")}-${String(ahora.getDate()).padStart(2, "0")}`;
}

const HOY = fechaLocal();
const ESTADOS = ["Pendiente", "Pagada", "Irregular"];

function lineaVacia() {
    return { descripcion: "", cantidad: "1", precioUnitario: "" };
}

const dia = (v) => String(v ?? "").slice(0, 10).split("-").reverse().join("/");

function dinero(valor) {
    return new Intl.NumberFormat("es-CR", { style: "currency", currency: "CRC" }).format(valor);
}

export default function FacturasPanel({ puedeCrear = false, puedeEditar = false }) {
    const [facturas, setFacturas] = useState([]);
    const [ventasGiras, setVentasGiras] = useState([]);
    const [errorVentasGiras, setErrorVentasGiras] = useState("");
    const [pagina, setPagina] = useState(1);
    const [tamano, setTamano] = useState(10);
    const [clientesDisponibles, setClientesDisponibles] = useState([]);
    const [form, setForm] = useState({
        cliente: "",
        tipo: "Venta",
        fechaEmision: HOY,
        lineas: [lineaVacia()],
    });
    const [filtro, setFiltro] = useState("Todas");
    const [busqueda, setBusqueda] = useState("");
    const [tipoFiltro, setTipoFiltro] = useState("Todos");
    const [cargando, setCargando] = useState(true);
    const [guardando, setGuardando] = useState(false);
    const [mensaje, setMensaje] = useState(null);
    const [facturaDetalle, setFacturaDetalle] = useState(null);
    const [facturaAcciones, setFacturaAcciones] = useState(null);
    const [registrarAbierto, setRegistrarAbierto] = useState(false);
    const [cobroForm, setCobroForm] = useState({
        estadoCobro: "Pendiente",
        fechaPago: "",
        metodoPago: "",
        referenciaPago: "",
        fechaEsperadaPago: "",
        montoPendiente: "",
        proximaFechaRevision: "",
        observacion: "",
        motivo: "",
    });

    async function cargar() {
        setCargando(true);
        try {
            setFacturas(await listarFacturas());
        } catch (error) {
            setMensaje({ tone: "error", text: error.message || "No se pudieron cargar las facturas." });
        } finally {
            setCargando(false);
        }
    }

    useEffect(() => {
        let activa = true;
        listarVentasGiras().then(ventas => { if (activa) setVentasGiras(ventas); })
            .catch(error => { if (activa) setErrorVentasGiras(error.message); });
        return () => { activa = false; };
    }, []);

    useEffect(() => {
        let vigente = true;
        Promise.all([listarFacturas(), listarClientes({ estado: "Activo" })])
            .then(([datos, clientesReales]) => {
                if (!vigente) return;
                setFacturas(datos);
                setClientesDisponibles(clientesReales);
                setForm((actual) => ({
                    ...actual,
                    cliente: actual.cliente || String(clientesReales[0]?.idCliente ?? ""),
                }));
            })
            .catch((error) => {
                if (vigente) setMensaje({ tone: "error", text: error.message || "No se pudieron cargar las facturas." });
            })
            .finally(() => {
                if (vigente) setCargando(false);
            });
        return () => { vigente = false; };
    }, []);

    const subtotal = useMemo(
        () => form.lineas.reduce((total, linea) => total + Number(linea.cantidad || 0) * Number(linea.precioUnitario || 0), 0),
        [form.lineas],
    );
    const impuesto = subtotal * 0.13;
    const total = subtotal + impuesto;
    const visibles = facturas.filter((factura) => {
        const coincideEstado = filtro === "Todas" || factura.estadoCobro === filtro;
        const texto = busqueda.trim().toLowerCase();
        const coincideTipo = tipoFiltro === "Todos" || factura.tipo === tipoFiltro;
        return coincideEstado && coincideTipo && (!texto ||
            [factura.numero, factura.cliente]
                .some((valor) => String(valor ?? "").toLowerCase().includes(texto)));
    });

    function actualizarLinea(indice, campo, valor) {
        setForm((actual) => ({
            ...actual,
            lineas: actual.lineas.map((linea, posicion) =>
                posicion === indice ? { ...linea, [campo]: valor } : linea),
        }));
    }

    async function guardar(event) {
        event.preventDefault();
        setMensaje(null);
        setGuardando(true);
        try {
            await registrarFactura({
                ...form,
                lineas: form.lineas.map((linea) => ({
                    ...linea,
                    cantidad: Number(linea.cantidad),
                    precioUnitario: Number(linea.precioUnitario),
                })),
            });
            setForm({ cliente: String(clientesDisponibles[0]?.idCliente ?? ""), tipo: "Venta", fechaEmision: HOY, lineas: [lineaVacia()] });
            setMensaje({ tone: "success", text: "Factura registrada correctamente." });
            setRegistrarAbierto(false);
            await cargar();
        } catch (error) {
            setMensaje({ tone: "error", text: error.message || "No se pudo registrar la factura." });
        } finally {
            setGuardando(false);
        }
    }

    function abrirGestionCobro(factura) {
        setFacturaAcciones(factura);
        setCobroForm({
            estadoCobro: ESTADOS.includes(factura.estadoCobro) ? factura.estadoCobro : "Pendiente",
            fechaPago: factura.fechaPago ?? "",
            metodoPago: factura.metodoPago ?? "",
            referenciaPago: factura.referenciaPago ?? "",
            fechaEsperadaPago: factura.fechaEsperadaPago ?? "",
            montoPendiente: factura.montoPendiente ?? "",
            proximaFechaRevision: factura.proximaFechaRevision ?? "",
            observacion: factura.observacionCobro ?? "",
            motivo: factura.motivoIrregularidad ?? "",
        });
    }

    async function guardarEstadoCobro(event) {
        event.preventDefault();
        const factura = facturaAcciones;
        const datos = {
            estadoCobro: cobroForm.estadoCobro,
            observacion: cobroForm.observacion,
        };

        if (cobroForm.estadoCobro === "Pagada") {
            datos.fechaPago = cobroForm.fechaPago || null;
            datos.metodoPago = cobroForm.metodoPago;
            datos.referenciaPago = cobroForm.referenciaPago;
        } else if (cobroForm.estadoCobro === "Pendiente") {
            datos.fechaEsperadaPago = cobroForm.fechaEsperadaPago || null;
        } else {
            datos.motivo = cobroForm.motivo;
            datos.montoPendiente = cobroForm.montoPendiente
                ? Number(cobroForm.montoPendiente)
                : null;
            datos.proximaFechaRevision = cobroForm.proximaFechaRevision || null;
        }

        try {
            await cambiarEstadoCobro(factura.idFactura, datos);
            setFacturaAcciones(null);
            await cargar();
        } catch (error) {
            setMensaje({ tone: "error", text: error.message || "No se pudo actualizar el estado." });
        }
    }

    const inputClass = "w-full px-3 py-2.5 rounded-lg text-sm bg-white";
    const inputStyle = { border: `1px solid ${COLORS.border}`, color: COLORS.charcoal };

    const suma = (lista) => lista.reduce((n, f) => n + f.total, 0);
    const porEstado = (e) => facturas.filter((f) => f.estadoCobro === e);
    const resumenFacturas = [
        { label: "Facturado en total", value: dinero(suma(facturas)), detalle: `${facturas.length} factura(s)` },
        { label: "Cobrado", value: dinero(suma(porEstado("Pagada"))), detalle: `${porEstado("Pagada").length} pagada(s)` },
        { label: "Pendiente o parcial", value: dinero(suma([...porEstado("Pendiente"), ...porEstado("Parcial")])), detalle: `${porEstado("Pendiente").length + porEstado("Parcial").length} sin pagar por completo`, color: "#B7791F" },
        { label: "Irregular", value: dinero(suma(porEstado("Irregular"))), detalle: `${porEstado("Irregular").length} con problema`, color: COLORS.red },
    ];

    async function descargar(factura) {
        try {
            guardarArchivo(await pdfFactura(factura.idFactura), `factura-${factura.numero}.pdf`);
        } catch (error) {
            setMensaje({ tone: "error", text: error.message || "No se pudo generar el PDF." });
            setFacturaDetalle(null);
        }
    }

    const paginaSegura = Math.min(pagina, Math.max(1, Math.ceil(visibles.length / tamano)));
    const paginaActual = visibles.slice((paginaSegura - 1) * tamano, paginaSegura * tamano);
    return (
        <section>
            <div className="mb-6 rounded-xl border border-gray-200 p-4">
                <h2 className="font-semibold">Ventas registradas en giras</h2>
                {errorVentasGiras && <Notice tone="error">{errorVentasGiras}</Notice>}
                {!errorVentasGiras && ventasGiras.length === 0 && <p className="text-sm mt-2">No hay ventas registradas en giras.</p>}
                {ventasGiras.map(venta => <p key={venta.idGiraVenta} className="text-sm mt-2">
                    GIR-{venta.idGira} · {venta.cliente} · {venta.equipo} · {venta.cantidad} · {dinero(venta.monto)} · {venta.estado}
                </p>)}
            </div>
            {mensaje && (!registrarAbierto || mensaje.tone !== "error") && (
                <Notice tone={mensaje.tone}>{mensaje.text}</Notice>
            )}
            <div className="mb-5 flex items-center justify-between gap-3">
                <div>
                    <h2 className="text-lg font-semibold" style={{ color: COLORS.charcoal }}>Facturas registradas</h2>
                    <p className="mt-1 text-sm" style={{ color: COLORS.muted }}>Consulte y gestione los estados de cobro.</p>
                </div>
                {puedeCrear && (<Button variant="primary" onClick={() => setRegistrarAbierto(true)} className="inline-flex items-center gap-2 whitespace-nowrap">
                    <Plus size={16} /> Registrar factura
                </Button>)}
            </div>
            <div>
                {registrarAbierto && <Modal open onClose={() => setRegistrarAbierto(false)} title="Registrar factura" subtitle="Venta, servicio o alquiler" icon={Plus} width="max-w-3xl">
                    <form onSubmit={guardar} className="rounded-xl p-1">
                        {mensaje?.tone === "error" && (
                            <Notice tone="error">{mensaje.text}</Notice>
                        )}
                    <div className="flex items-center justify-between mb-5">
                        <div>
                            <h2 className="text-base font-semibold" style={{ color: COLORS.charcoal }}>Registrar factura</h2>
                            <p className="text-xs mt-1" style={{ color: COLORS.muted }}>Venta, servicio o alquiler</p>
                        </div>
                        <Plus size={18} color={COLORS.green} />
                    </div>
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                        <FieldLabel label="Cliente">
                            <select className={inputClass} style={inputStyle} value={form.cliente} onChange={(e) => setForm({ ...form, cliente: e.target.value })}>
                                {clientesDisponibles.map((cliente) => (
                                    <option key={cliente.idCliente} value={cliente.idCliente}>{cliente.empresa}</option>
                                ))}
                            </select>
                        </FieldLabel>
                        <FieldLabel label="Tipo">
                            <select className={inputClass} style={inputStyle} value={form.tipo} onChange={(e) => setForm({ ...form, tipo: e.target.value })}>
                                <option>Venta</option><option>Servicio</option><option>Alquiler</option>
                            </select>
                        </FieldLabel>
                        <FieldLabel label="Fecha de emisión">
                            <input required type="date" max={HOY} className={inputClass} style={inputStyle} value={form.fechaEmision} onChange={(e) => setForm({ ...form, fechaEmision: e.target.value })} />
                        </FieldLabel>
                    </div>
                    <div className="mt-5">
                        <div className="flex items-center justify-between mb-2">
                            <span className="text-[11px] uppercase tracking-wide" style={{ color: COLORS.muted, fontWeight: 600 }}>Líneas</span>
                            <button
                                type="button"
                                className="inline-flex items-center gap-2 rounded-lg px-3 py-2 text-sm"
                                style={{ color: COLORS.green, border: `1px solid ${COLORS.green}` }}
                                onClick={() => setForm({ ...form, lineas: [...form.lineas, lineaVacia()] })}
                            >
                                <Plus size={16} />
                                Agregar línea
                            </button>
                        </div>
                        {form.lineas.map((linea, indice) => (
                            <div key={indice} className="grid grid-cols-[1fr_70px_100px_28px] gap-2 mb-2 items-end">
                                <input required placeholder="Descripción" aria-label={`Descripción de la línea ${indice + 1}`} className={inputClass} style={inputStyle} value={linea.descripcion} onChange={(e) => actualizarLinea(indice, "descripcion", e.target.value)} />
                                <input required min="0.01" step="0.01" type="number" placeholder="Cant." aria-label={`Cantidad de la línea ${indice + 1}`} className={inputClass} style={inputStyle} value={linea.cantidad} onChange={(e) => actualizarLinea(indice, "cantidad", e.target.value)} />
                                <input required min="0" step="0.01" type="number" placeholder="Precio" aria-label={`Precio unitario de la línea ${indice + 1}`} className={inputClass} style={inputStyle} value={linea.precioUnitario} onChange={(e) => actualizarLinea(indice, "precioUnitario", e.target.value)} />
                                <button type="button" aria-label="Eliminar línea" disabled={form.lineas.length === 1} onClick={() => setForm({ ...form, lineas: form.lineas.filter((_, posicion) => posicion !== indice) })}><Trash2 size={16} color={form.lineas.length === 1 ? "#E8A6A1" : COLORS.red} /></button>
                            </div>
                        ))}
                    </div>
                    <div className="border-t mt-5 pt-4 text-sm space-y-1" style={{ borderColor: COLORS.border }}>
                        <div className="flex justify-between"><span>Subtotal</span><strong>{dinero(subtotal)}</strong></div>
                        <div className="flex justify-between"><span>Impuesto (13%)</span><strong>{dinero(impuesto)}</strong></div>
                        <div className="flex justify-between text-base pt-1"><span>Total</span><strong style={{ color: COLORS.greenDark }}>{dinero(total)}</strong></div>
                    </div>
                    <Button type="submit" variant="primary" className="w-full mt-5" disabled={guardando}>{guardando ? "Guardando..." : "Registrar factura"}</Button>
                    </form>
                </Modal>}

                <div>
                    {!cargando && facturas.length > 0 && <Resumen items={resumenFacturas} />}
                    <div className="flex flex-wrap items-center justify-between gap-3 mb-4">
                        <p className="text-xs" style={{ color: COLORS.muted }}>{visibles.length} registro(s)</p>
                        <div className="flex flex-wrap gap-2">
                            <input
                                className="px-3 py-2 rounded-lg text-sm bg-white min-w-[220px]"
                                style={inputStyle}
                                placeholder="Buscar por factura o cliente"
                                value={busqueda}
                                onChange={(e) => setBusqueda(e.target.value)}
                                aria-label="Buscar facturas"
                            />
                            <select aria-label="Filtrar por tipo" className="px-3 py-2 rounded-lg text-sm bg-white" style={inputStyle} value={tipoFiltro} onChange={(e) => setTipoFiltro(e.target.value)}><option>Todos</option><option>Venta</option><option>Servicio</option><option>Alquiler</option></select>
                            <select aria-label="Filtrar por estado de cobro" className="px-3 py-2 rounded-lg text-sm bg-white" style={inputStyle} value={filtro} onChange={(e) => setFiltro(e.target.value)}><option>Todas</option>{ESTADOS.map((estado) => <option key={estado}>{estado}</option>)}</select>
                        </div>
                    </div>
                    <div className="overflow-x-auto rounded-xl" style={{ border: `1px solid ${COLORS.border}` }}>
                        <table className="w-full text-sm"><thead><tr className="text-left" style={{ backgroundColor: COLORS.greenTint, color: COLORS.charcoal }}><th className="px-4 py-3">Factura</th><th className="px-4 py-3">Cliente</th><th className="px-4 py-3">Fecha</th><th className="px-4 py-3">Tipo</th><th className="px-4 py-3">Total</th><th className="px-4 py-3">Cobro</th><th className="px-4 py-3 min-w-[190px]">Acción</th></tr></thead>
                            <tbody>{paginaActual.map((factura) => <tr key={factura.idFactura} style={{ borderTop: `1px solid ${COLORS.border}` }}><td className="px-4 py-3 font-medium">{factura.numero}</td><td className="px-4 py-3">{factura.cliente}</td><td className="px-4 py-3 whitespace-nowrap">{dia(factura.fechaEmision)}</td><td className="px-4 py-3">{factura.tipo}</td><td className="px-4 py-3">{dinero(factura.total)}</td><td className="px-4 py-3"><StatusBadge value={factura.estadoCobro} /></td>                            <td className="px-4 py-3 whitespace-nowrap"><div className="flex items-center gap-2"><Button className="inline-flex items-center justify-center gap-1.5 whitespace-nowrap px-3 py-2" onClick={() => setFacturaDetalle(factura)} aria-label={`Ver detalle de ${factura.numero}`} title="Ver detalle"><Eye size={15} /> <span>Detalle</span></Button>{puedeEditar && (<Button className="inline-flex items-center justify-center gap-1.5 whitespace-nowrap px-3 py-2" onClick={() => abrirGestionCobro(factura)} aria-label={`Gestionar cobro de ${factura.numero}`} title="Gestionar cobro"><MoreHorizontal size={15} /> <span>Gestionar cobro</span></Button>)}</div></td></tr>)}</tbody>
                        </table>
                        {visibles.length > 0 && <Paginacion total={visibles.length} page={paginaSegura} pageSize={tamano} onPageChange={setPagina} onPageSizeChange={(n) => { setTamano(n); setPagina(1); }} sizes={[10, 25, 50]} itemLabel="facturas" />}
                        {!cargando && visibles.length === 0 && <p className="text-sm text-center py-8" style={{ color: COLORS.muted }}>No hay facturas para este filtro.</p>}
                    </div>
                </div>
            </div>
            <Modal
                open={Boolean(facturaDetalle)}
                onClose={() => setFacturaDetalle(null)}
                title="Detalle de la factura"
                icon={Eye}
                width="max-w-2xl"
                footer={<>
                    <Button onClick={() => setFacturaDetalle(null)}>Cerrar</Button>
                    <Button variant="primary" onClick={() => descargar(facturaDetalle)}><Download size={14} className="inline mr-1.5" />Descargar PDF</Button>
                </>}
            >
                {facturaDetalle && <Hoja tipo="Factura" numero={facturaDetalle.numero} estado={facturaDetalle.estadoCobro} fecha={dia(facturaDetalle.fechaEmision)}>
                    <Partes items={[
                        { label: "Facturado a", value: facturaDetalle.cliente },
                        { label: "Correo", value: facturaDetalle.correoCliente },
                        { label: "Tipo", value: facturaDetalle.tipo },
                    ]} />
                    <table className="w-full text-sm">
                        <thead>
                            <tr className="text-left" style={{ borderBottom: `2px solid ${COLORS.greenDark}`, color: COLORS.muted }}>
                                <th scope="col" className="py-2 text-xs">Descripción</th>
                                <th scope="col" className="py-2 text-xs text-right">Cant.</th>
                                <th scope="col" className="py-2 text-xs text-right">Precio</th>
                                <th scope="col" className="py-2 text-xs text-right">Total</th>
                            </tr>
                        </thead>
                        <tbody>
                            {(facturaDetalle.lineas ?? []).map((linea, indice) => (
                                <tr key={indice} style={{ borderBottom: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}>
                                    <td className="py-2.5 pr-3">{linea.descripcion}</td>
                                    <td className="py-2.5 text-right tabular-nums">{linea.cantidad}</td>
                                    <td className="py-2.5 text-right tabular-nums whitespace-nowrap">{dinero(linea.precioUnitario)}</td>
                                    <td className="py-2.5 text-right tabular-nums whitespace-nowrap" style={{ fontWeight: 600 }}>{dinero(linea.total ?? linea.cantidad * linea.precioUnitario)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                    <Totales filas={[{ label: "Subtotal", value: dinero(facturaDetalle.subtotal) }, { label: "Impuesto (13%)", value: dinero(facturaDetalle.impuesto) }]}
                        total={{ label: "Total", value: dinero(facturaDetalle.total) }} />
                    {facturaDetalle.estadoCobro === "Irregular" && <div className="rounded-xl p-3 text-sm" style={{ backgroundColor: COLORS.redTint, color: COLORS.red }}>
                        <p><strong>Motivo de la irregularidad:</strong> {facturaDetalle.motivoIrregularidad || "Sin motivo registrado. Use “Gestionar cobro” para anotarlo."}</p>
                        {facturaDetalle.montoPendiente != null && <p>Monto pendiente: {dinero(facturaDetalle.montoPendiente)}</p>}
                        {facturaDetalle.proximaFechaRevision && <p>Próxima revisión: {dia(facturaDetalle.proximaFechaRevision)}</p>}
                    </div>}
                    {facturaDetalle.estadoCobro === "Pagada" && facturaDetalle.fechaPago && (
                        <p className="text-sm rounded-xl p-3" style={{ backgroundColor: COLORS.greenTint, color: COLORS.charcoal }}>
                            Pagada el {dia(facturaDetalle.fechaPago)} · {facturaDetalle.metodoPago} · referencia {facturaDetalle.referenciaPago}
                        </p>
                    )}
                </Hoja>}
            </Modal>
            <Modal open={Boolean(facturaAcciones)} onClose={() => setFacturaAcciones(null)} title={`Gestionar cobro · ${facturaAcciones?.numero ?? ""}`} subtitle="Seleccione el estado y complete la información correspondiente" icon={MoreHorizontal} width="max-w-xl">
                <form onSubmit={guardarEstadoCobro} className="space-y-4">
                    <FieldLabel label="Estado de cobro">
                        <select className={inputClass} style={inputStyle} value={cobroForm.estadoCobro} onChange={(e) => setCobroForm({ ...cobroForm, estadoCobro: e.target.value })}>
                            {ESTADOS.map((estado) => <option key={estado}>{estado}</option>)}
                        </select>
                    </FieldLabel>
                    {cobroForm.estadoCobro === "Pagada" && <div className="grid gap-4 sm:grid-cols-2">
                        <FieldLabel label="Fecha de pago"><input required type="date" max={HOY} className={inputClass} style={inputStyle} value={cobroForm.fechaPago} onChange={(e) => setCobroForm({ ...cobroForm, fechaPago: e.target.value })} /></FieldLabel>
                        <FieldLabel label="Método de pago"><select required className={inputClass} style={inputStyle} value={cobroForm.metodoPago} onChange={(e) => setCobroForm({ ...cobroForm, metodoPago: e.target.value })}><option value="">Seleccione un método</option><option>Transferencia bancaria</option><option>Tarjeta</option><option>Efectivo</option><option>Cheque</option><option>Sinpe Móvil</option></select></FieldLabel>
                        <FieldLabel label="Referencia"><input required className={inputClass} style={inputStyle} value={cobroForm.referenciaPago} onChange={(e) => setCobroForm({ ...cobroForm, referenciaPago: e.target.value })} /></FieldLabel>
                        <FieldLabel label="Observación"><input className={inputClass} style={inputStyle} value={cobroForm.observacion} onChange={(e) => setCobroForm({ ...cobroForm, observacion: e.target.value })} /></FieldLabel>
                    </div>}
                    {cobroForm.estadoCobro === "Pendiente" && <div className="grid gap-4 sm:grid-cols-2">
                        <FieldLabel label="Fecha esperada de pago"><input required type="date" className={inputClass} style={inputStyle} value={cobroForm.fechaEsperadaPago} onChange={(e) => setCobroForm({ ...cobroForm, fechaEsperadaPago: e.target.value })} /></FieldLabel>
                        <FieldLabel label="Observación"><input className={inputClass} style={inputStyle} value={cobroForm.observacion} onChange={(e) => setCobroForm({ ...cobroForm, observacion: e.target.value })} /></FieldLabel>
                    </div>}
                    {cobroForm.estadoCobro === "Irregular" && <div className="grid gap-4 sm:grid-cols-2">
                        <FieldLabel label="Motivo"><input required className={inputClass} style={inputStyle} value={cobroForm.motivo} onChange={(e) => setCobroForm({ ...cobroForm, motivo: e.target.value })} /></FieldLabel>
                        <FieldLabel label="Monto pendiente"><input required min="0.01" step="0.01" type="number" className={inputClass} style={inputStyle} value={cobroForm.montoPendiente} onChange={(e) => setCobroForm({ ...cobroForm, montoPendiente: e.target.value })} /></FieldLabel>
                        <FieldLabel label="Próxima fecha de revisión"><input required type="date" className={inputClass} style={inputStyle} value={cobroForm.proximaFechaRevision} onChange={(e) => setCobroForm({ ...cobroForm, proximaFechaRevision: e.target.value })} /></FieldLabel>
                        <FieldLabel label="Observación"><input className={inputClass} style={inputStyle} value={cobroForm.observacion} onChange={(e) => setCobroForm({ ...cobroForm, observacion: e.target.value })} /></FieldLabel>
                    </div>}
                    <div className="flex justify-end gap-2 border-t pt-4" style={{ borderColor: COLORS.border }}>
                        <Button type="button" onClick={() => setFacturaAcciones(null)}>Cancelar</Button>
                        <Button type="submit" variant="primary">Guardar estado</Button>
                    </div>
                </form>
            </Modal>
        </section>
    );
}
