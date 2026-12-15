import { useEffect, useState } from "react";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { Eye } from "lucide-react";
import { Button, FieldLabel, Notice } from "../ui";
import StatusBadge from "../StatusBadge";
import { listarBoletasPendientesGiras } from "../../services/girasService";

const tipos = [
    { id: "Programada", nombre: "Mantenimiento programado" },
    { id: "Express", nombre: "Express (emergencia)" },
    { id: "Instalacion", nombre: "Instalación de repetidora" },
];

function dentro(gira, desde, hasta) {
    const fecha = gira.fechaInicio.slice(0, 10);
    return (!desde || fecha >= desde) && (!hasta || fecha <= hasta);
}

function resumen(giras) {
    return tipos.map(tipo => {
        const coincidencias = giras.filter(g => g.tipo === tipo.id);
        const conDuracion = coincidencias.filter(g => g.estado === "Cerrada" && g.minutosReales != null && g.minutosEstimadosCierre != null);
        const desviacion = conDuracion.length
            ? conDuracion.reduce((suma, g) => suma + g.minutosReales - g.minutosEstimadosCierre, 0) / conDuracion.length
            : null;
        return { ...tipo, cantidad: coincidencias.length, porcentaje: giras.length ? coincidencias.length * 100 / giras.length : 0, desviacion };
    });
}

const filtroInicial = { desde: "", hasta: "", tipo: "", comparar: false, desde2: "", hasta2: "" };
const numero = new Intl.NumberFormat("es-CR", { maximumFractionDigits: 1 });
const fechaReporte = new Intl.DateTimeFormat("es-CR", { dateStyle: "short" });
const tabla = "w-full text-left text-sm [&_td]:px-4 [&_td]:py-3 [&_th]:px-4 [&_th]:py-3 [&_th]:whitespace-nowrap";
const panel = "overflow-hidden rounded-xl border border-gray-200 bg-white";

export default function ReportesGiras({ giras, onSeleccionar }) {
    const [filtro, setFiltro] = useState(filtroInicial);
    const [pendientes, setPendientes] = useState(null);
    const [errorPendientes, setErrorPendientes] = useState("");

    useEffect(() => {
        let vigente = true;
        listarBoletasPendientesGiras()
            .then(datos => {
                if (!vigente) return;
                setPendientes(datos);
                setErrorPendientes("");
            })
            .catch(error => {
                if (vigente) setErrorPendientes(error.message || "No se pudieron consultar las boletas pendientes.");
            });
        return () => { vigente = false; };
    }, [giras]);
    const cambiar = (campo, valor) => setFiltro(actual => ({ ...actual, [campo]: valor }));
    const rangoInvalido = (filtro.desde && filtro.hasta && filtro.desde > filtro.hasta) ||
        (filtro.comparar && filtro.desde2 && filtro.hasta2 && filtro.desde2 > filtro.hasta2);
    const operativas = giras.filter(g => g.estado !== "Cancelada");
    const periodo = operativas.filter(g => dentro(g, filtro.desde, filtro.hasta));
    const segundo = operativas.filter(g => dentro(g, filtro.desde2, filtro.hasta2));
    const visible = periodo.filter(g => !filtro.tipo || g.tipo === filtro.tipo);
    const primeraTabla = resumen(periodo);
    const segundaTabla = resumen(segundo);
    const filas = primeraTabla.filter(tipo => !filtro.tipo || tipo.id === filtro.tipo);
    const pendientesPorGira = new Map();
    for (const boleta of pendientes ?? []) {
        if (!pendientesPorGira.has(boleta.idGira)) pendientesPorGira.set(boleta.idGira, []);
        pendientesPorGira.get(boleta.idGira).push(boleta);
    }

    return <section className="space-y-4" aria-label="Reportes de giras">
        <div className={panel + " space-y-4 p-4"}>
            <div className="flex flex-wrap items-center justify-between gap-2">
                <h3 className="font-semibold">Filtros del reporte</h3>
                <Button variant="ghost" disabled={!Object.values(filtro).some(Boolean)} onClick={() => setFiltro(filtroInicial)}>Limpiar filtros</Button>
            </div>
            <div className="grid items-end gap-3 sm:grid-cols-2 lg:grid-cols-4">
                <FieldLabel label="Desde">
                    <input className={inputClass} style={inputStyle} type="date" value={filtro.desde} onChange={e => cambiar("desde", e.target.value)} />
                </FieldLabel>
                <FieldLabel label="Hasta">
                    <input className={inputClass} style={inputStyle} type="date" value={filtro.hasta} onChange={e => cambiar("hasta", e.target.value)} />
                </FieldLabel>
                <FieldLabel label="Tipo de gira">
                    <select className={inputClass} style={inputStyle} value={filtro.tipo} onChange={e => cambiar("tipo", e.target.value)}>
                        <option value="">Todos los tipos</option>
                        {tipos.map(t => <option value={t.id} key={t.id}>{t.nombre}</option>)}
                    </select>
                </FieldLabel>
                <label className="inline-flex items-center gap-2 py-2.5 text-sm">
                    <input className="accent-[#5EB453]" type="checkbox" checked={filtro.comparar} onChange={e => cambiar("comparar", e.target.checked)} />
                    Comparar períodos
                </label>
            </div>
            {filtro.comparar && <fieldset className="rounded-lg bg-[#F6FAF5] p-3">
                <legend className="px-1 text-sm font-semibold">Segundo período</legend>
                <div className="grid gap-3 sm:grid-cols-2 lg:max-w-lg">
                    <FieldLabel label="Desde (segundo período)"><input className={inputClass} style={inputStyle} type="date" value={filtro.desde2} onChange={e => cambiar("desde2", e.target.value)} /></FieldLabel>
                    <FieldLabel label="Hasta (segundo período)"><input className={inputClass} style={inputStyle} type="date" value={filtro.hasta2} onChange={e => cambiar("hasta2", e.target.value)} /></FieldLabel>
                </div>
            </fieldset>}
        </div>
        {rangoInvalido ? <Notice tone="error">La fecha inicial debe ser anterior o igual a la final.</Notice> : <>
            <section className={panel}>
                <div className="px-4 py-3"><h3 className="font-semibold">Resumen por tipo</h3><p className="mt-1 text-xs text-gray-600">La desviación compara los minutos reales con los estimados de las giras cerradas.</p></div>
                <div className="overflow-x-auto">
                    <table aria-label="Resumen por tipo" className={tabla}>
                        <thead style={{ backgroundColor: COLORS.greenTint }}><tr>
                            <th scope="col">Tipo de gira</th><th scope="col">Cantidad</th><th scope="col">% del período</th><th scope="col">Desviación promedio</th>
                            {filtro.comparar && <><th scope="col">Cantidad · período 2</th><th scope="col">% · período 2</th></>}
                        </tr></thead>
                        <tbody className="divide-y divide-gray-200">{filas.map(tipo => {
                            const otro = segundaTabla.find(t => t.id === tipo.id);
                            return <tr key={tipo.id}>
                                <td className="font-medium">{tipo.nombre}</td><td>{tipo.cantidad}</td><td>{numero.format(tipo.porcentaje)} %</td>
                                <td>{tipo.desviacion == null ? "Sin datos" : (tipo.desviacion > 0 ? "+" : "") + numero.format(tipo.desviacion) + " min"}</td>
                                {filtro.comparar && <><td>{otro.cantidad}</td><td>{numero.format(otro.porcentaje)} %</td></>}
                            </tr>;
                        })}</tbody>
                    </table>
                </div>
            </section>
            <section className={panel}>
                <h3 className="px-4 py-3 font-semibold">Giras del período ({visible.length})</h3>
                {visible.length === 0 ? <p className="border-t border-gray-200 p-6 text-center text-sm text-gray-600">No hay giras para los filtros seleccionados.</p> :
                    <div className="overflow-x-auto">
                        <table aria-label="Giras del período" className={tabla}>
                            <thead style={{ backgroundColor: COLORS.greenTint }}><tr><th scope="col">Gira</th><th scope="col">Tipo</th><th scope="col">Fecha</th><th scope="col">Estado</th><th scope="col">Acción</th></tr></thead>
                            <tbody className="divide-y divide-gray-200">{visible.map(g => <tr key={g.idGira}>
                                <td><span className="block font-medium">{g.nombre}</span><span className="text-xs text-gray-600">{g.codigo}</span></td>
                                <td>{tipos.find(t => t.id === g.tipo)?.nombre ?? g.tipo}</td>
                                <td className="whitespace-nowrap">{fechaReporte.format(new Date(g.fechaInicio.slice(0, 10) + "T12:00:00"))}</td>
                                <td><StatusBadge value={g.estado} /></td>
                                <td><Button className="inline-flex items-center gap-2 whitespace-nowrap" onClick={() => onSeleccionar(g)}><Eye size={15} /> Ver gira</Button></td>
                            </tr>)}</tbody>
                        </table>
                    </div>}
            </section>
        </>}
        <section className={panel}>
            <div className="px-4 py-3">
                <h3 className="font-semibold">Boletas pendientes de giras cerradas{pendientes && !errorPendientes ? ` (${pendientes.length})` : ""}</h3>
                <p className="mt-1 text-xs text-gray-600">Giras agrupadas por su boleta pendiente más antigua.</p>
            </div>
            {errorPendientes ? <div className="px-4"><Notice tone="error">{errorPendientes}</Notice></div>
                : pendientes === null ? <p role="status" className="px-4 pb-4 text-sm text-gray-600">Consultando boletas…</p>
                : pendientes.length === 0 ? <p className="border-t border-gray-200 p-5 text-center text-sm text-gray-600">No hay boletas pendientes.</p>
                : [...pendientesPorGira].map(([idGira, boletas]) => {
                    const gira = giras.find(g => g.idGira === idGira);
                    return <article key={idGira} className="border-t border-gray-200 px-4 py-3">
                        <div className="flex flex-wrap items-center justify-between gap-3">
                            <h4 className="text-sm font-semibold">{gira ? `${gira.codigo} · ${gira.nombre}` : boletas[0]?.codigoGira}</h4>
                            {gira && <Button onClick={() => onSeleccionar(gira)}>Ver gira</Button>}
                        </div>
                        <ul className="mt-2 divide-y divide-gray-200 rounded-lg bg-[#F6FAF5] px-3">
                            {boletas.map(boleta => <li key={boleta.idTicket} className="flex flex-wrap items-center justify-between gap-2 py-2 text-sm">
                                <span>Boleta {boleta.numeroBoleta ?? boleta.idTicket} · {boleta.cliente}</span>
                                <StatusBadge value={boleta.estado} />
                            </li>)}
                        </ul>
                    </article>;
                })}
        </section>
    </section>;
}
