import { Plus } from "lucide-react";
import { Button, Notice, Pill } from "../ui";
import { COLORS } from "../uiTheme";
import Informes from "../informes/Informes";
import { colones, useIndicadores } from "./useIndicadores";
import { destinoAlerta, ENLACE_ALERTA } from "./destinoAlerta";

const plural = (n, uno, varios) => `${n} ${n === 1 ? uno : varios}`;

function tarjetas(d, esTecnico) {
    const mes = new Date(d.actualizado).toLocaleDateString("es-CR", { month: "long" });
    const lista = [];
    if (d.boletas) {
        const b = d.boletas;
        lista.push({
            titulo: esTecnico ? "Mis boletas abiertas" : "Boletas abiertas", valor: b.abiertas, modulo: "tickets",
            detalle: esTecnico ? (b.abiertas === 0 ? "No tiene boletas pendientes" : "Asignadas a usted")
                : b.abiertas === 0 ? "No hay boletas pendientes"
                : b.abiertas === 1 ? `Boleta ${b.primeraBoleta} ${b.primerTecnico ? "asignada a " + b.primerTecnico : "sin técnico"}`
                    : plural(b.sinTecnico, "boleta sin técnico", "boletas sin técnico"),
        });
    }
    if (d.giras && esTecnico) {
        lista.push({
            titulo: "Mis giras pendientes", valor: d.giras.pendientes, modulo: "giras",
            detalle: d.giras.pendientes === 0 ? "No tiene giras programadas" : d.giras.enCurso > 0 ? plural(d.giras.enCurso, "gira en curso", "giras en curso") : "Planificadas, ninguna en curso",
        });
    }
    if (d.contratos) {
        const c = d.contratos;
        lista.push({
            titulo: "Contratos vigentes", valor: c.vigentes, modulo: "alquiler",
            detalle: `De ${plural(c.clientesConContrato, "cliente", "clientes")} · ${c.porVencer} por vencer en 90 días` + (c.programados > 0 ? ` · ${c.programados} por iniciar` : ""),
        });
    }
    if (d.facturacion) {
        const f = d.facturacion;
        lista.push({
            titulo: `Facturado en ${mes}`, valor: f.facturasMes === 0 ? "Sin datos" : colones(f.totalMes), modulo: "contratos",
            detalle: f.facturasMes === 0 ? "No hay facturas este mes" : plural(f.facturasMes, "factura emitida", "facturas emitidas") + (f.totalMesUsd > 0 ? ` · además $${f.totalMesUsd.toLocaleString("es-CR")}` : ""),
        });
    }
    if (d.frecuencias) lista.push({ titulo: "Frecuencias vigentes", valor: d.frecuencias.vigentes, modulo: "frecuencias", detalle: `${d.frecuencias.porRenovar} por renovar · ${plural(d.frecuencias.vencidas, "vencida sin renovación", "vencidas sin renovación")}` });
    return lista;
}

export default function InicioResumen({ user, puedeRegistrarBoleta, onRegistrarBoleta, onNavegar }) {
    const { datos, error } = useIndicadores();
    const esTecnico = /^t[eé]cnico$/i.test(user.role ?? "");
    const hora = new Date().getHours();
    const saludo = hora < 12 ? "Buenos días" : hora < 19 ? "Buenas tardes" : "Buenas noches";
    const actualizado = datos && new Date(datos.actualizado);

    return (
        <>
            <div className="flex flex-wrap items-start justify-between gap-4 pr-14">
                <div>
                    <h1 className="text-3xl" style={{ color: COLORS.charcoal, fontWeight: 600 }}>{saludo}, {user.name.split(" ")[0]}</h1>
                    <p className="text-sm mt-1" style={{ color: COLORS.muted }}>
                        Resumen con datos reales del sistema
                        {actualizado && ` · actualizado el ${actualizado.toLocaleDateString("es-CR")} a las ${actualizado.toLocaleTimeString("es-CR", { hour: "numeric", minute: "2-digit" })}`}
                    </p>
                </div>
                {puedeRegistrarBoleta && <Button variant="primary" onClick={onRegistrarBoleta}><Plus size={14} className="inline mr-2" />Registrar boleta</Button>}
            </div>

            {error && <div className="mt-4"><Notice tone="error">No se pudieron cargar los indicadores. {error}</Notice></div>}
            {!datos && !error && <p role="status" className="mt-6 text-sm" style={{ color: COLORS.muted }}>Cargando indicadores...</p>}

            {datos && (
                <div className="mt-6 grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3">
                    {tarjetas(datos, esTecnico).map((t) => (
                        <button key={t.titulo} type="button" onClick={() => onNavegar({ moduleId: t.modulo })} className="text-left rounded-2xl bg-white p-4" style={{ border: `1px solid ${COLORS.border}` }}>
                            <span className="block text-xs" style={{ color: COLORS.muted }}>{t.titulo}</span>
                            <span className="block text-3xl mt-2" style={{ color: COLORS.charcoal, fontWeight: 700 }}>{t.valor}</span>
                            <span className="block text-xs mt-2" style={{ color: COLORS.muted }}>{t.detalle}</span>
                        </button>
                    ))}
                </div>
            )}

            <div className="mt-4 grid grid-cols-1 lg:grid-cols-3 gap-4 items-start">
                <section className="lg:col-span-2 rounded-2xl bg-white p-5" style={{ border: `1px solid ${COLORS.border}` }} aria-labelledby="titulo-pendientes">
                    <h2 id="titulo-pendientes" className="text-lg mb-3" style={{ color: COLORS.charcoal, fontWeight: 600 }}>Requiere atención</h2>
                    <p className="text-xs -mt-2 mb-3" style={{ color: COLORS.muted }}>Alertas de los módulos a los que tiene acceso, con el motivo de cada una.</p>
                    {!datos ? <p className="text-sm" style={{ color: COLORS.muted }}>{error ? "Sin datos" : "Cargando..."}</p>
                        : datos.pendientes.length === 0 ? <p className="text-sm py-6 text-center" style={{ color: COLORS.muted }}>No hay pendientes. Todo está al día.</p>
                            : (
                                <ul>
                                    {datos.pendientes.map((a) => (
                                        <li key={a.clave} className="flex flex-wrap items-center gap-3 py-2.5" style={{ borderTop: `1px solid ${COLORS.border}` }}>
                                            <Pill tone={a.urgencia === 3 ? "negative" : "warning"}>{a.categoria}</Pill>
                                            <span className="flex-1 min-w-48 text-sm" style={{ color: COLORS.charcoal }}>
                                                {a.titulo}
                                                {a.detalle && <span className="block text-xs" style={{ color: COLORS.muted }}>{a.detalle}</span>}
                                            </span>
                                            <button type="button" onClick={() => onNavegar(destinoAlerta(a))} className="text-xs underline" style={{ color: COLORS.greenDark, fontWeight: 600 }}>
                                                {ENLACE_ALERTA[a.entidad] ?? "Abrir"}<span className="sr-only">: {a.titulo}</span>
                                            </button>
                                        </li>
                                    ))}
                                </ul>
                            )}
                    {!esTecnico && datos && datos.totalPendientes > datos.pendientes.length && (
                        <button type="button" onClick={() => onNavegar({ moduleId: "dashboard" })} className="mt-3 text-sm underline" style={{ color: COLORS.greenDark }}>
                            Ver los {datos.totalPendientes} pendientes
                        </button>
                    )}
                </section>
                {!esTecnico && <Informes />}
            </div>
        </>
    );
}
