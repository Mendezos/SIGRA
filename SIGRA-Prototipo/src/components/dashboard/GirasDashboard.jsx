import { NOMBRE_TIPO_GIRA, nombreTipoGira } from "../giras/tiposGira";
import { useCallback, useEffect, useState } from "react";
import { CalendarCheck, Download, MapPinned, PlayCircle, RefreshCw, Route } from "lucide-react";
import StatusBadge from "../StatusBadge";
import { Button, FieldLabel, Notice } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { ApiError } from "../../services/apiClient";
import { obtenerDashboardGiras } from "../../services/dashboardService";
import { generarInforme, guardarArchivo } from "../../services/inicioService";
import { Columnas, Indicador, SinDatos, Tarjeta } from "../charts/Tablero";
import { AVISO, PALETA } from "../charts/paleta";

const SIN_FILTROS = { tipo: "", desde: "", hasta: "" };
const TIPOS = Object.entries(NOMBRE_TIPO_GIRA);
const MESES = ["ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic"];
const mesCorto = (v) => `${MESES[Number(String(v).slice(5, 7)) - 1]} ${String(v).slice(2, 4)}`;
const fecha = (v) => (v ? String(v).slice(0, 10).split("-").reverse().join("/") : "Nunca");
const hora = (v) => String(v).slice(11, 16);
const DIAS_SIN_VISITA = 90;

const Tabla = ({ columnas, children }) => (
    <div className="overflow-auto max-h-80 rounded-xl" style={{ border: `1px solid ${COLORS.border}` }}>
        <table className="w-full text-sm">
            <thead><tr className="text-left" style={{ backgroundColor: COLORS.greenTint }}>{columnas.map((c) => <th key={c} scope="col" className="px-3 py-2 text-xs whitespace-nowrap">{c}</th>)}</tr></thead>
            <tbody>{children}</tbody>
        </table>
    </div>
);
const Celda = ({ children, fuerte }) => <td className="px-3 py-2" style={{ color: COLORS.charcoal, fontWeight: fuerte ? 600 : 400 }}>{children}</td>;

// Panel de giras (DAR-023 a 028): giras del día, historial, productividad, cobertura y cumplimiento; todo exportable.
export default function GirasDashboard() {
    const [filtros, setFiltros] = useState(SIN_FILTROS);
    const [datos, setDatos] = useState(null);
    const [error, setError] = useState("");
    const [cargando, setCargando] = useState(false);
    const [exportando, setExportando] = useState("");
    const rangoInvalido = Boolean(filtros.desde && filtros.hasta && filtros.desde > filtros.hasta);
    const set = (campo) => (e) => setFiltros((f) => ({ ...f, [campo]: e.target.value }));

    const cargar = useCallback(async () => {
        setCargando(true);
        try {
            setDatos(await obtenerDashboardGiras(filtros));
            setError("");
        } catch (e) {
            setError(e instanceof ApiError ? e.message : "No se pudo cargar el panel de giras.");
        } finally {
            setCargando(false);
        }
    }, [filtros]);

    useEffect(() => {
        if (rangoInvalido) return undefined;
        let activo = true;
        Promise.resolve().then(() => activo && cargar());
        const cada = setInterval(() => activo && cargar(), 60000);
        return () => { activo = false; clearInterval(cada); };
    }, [cargar, rangoInvalido]);

    async function exportar(clave, formato) {
        setError("");
        setExportando(clave + formato);
        try {
            const hoy = new Date().toISOString().slice(0, 10);
            const inicio = filtros.desde || `${new Date().getFullYear() - 1}-01-01`;
            guardarArchivo(await generarInforme({ clave, desde: inicio, hasta: filtros.hasta || hoy, formato }), `${clave}.${formato === "pdf" ? "pdf" : "xlsx"}`);
        } catch (e) {
            setError(e.message);
        } finally {
            setExportando("");
        }
    }
    const botonesExportar = (clave) => (
        <span className="flex gap-1.5">
            {["pdf", "excel"].map((f) => (
                <button key={f} type="button" onClick={() => exportar(clave, f)} disabled={Boolean(exportando)} className="flex items-center gap-1 text-xs rounded-lg px-2.5 py-1.5" style={{ border: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}>
                    <Download size={12} />{exportando === clave + f ? "..." : f === "pdf" ? "PDF" : "Excel"}
                </button>
            ))}
        </span>
    );

    const hoy = datos?.hoy ?? [];
    const cuenta = (e) => hoy.filter((g) => g.estado === e).length;
    const productividad = datos?.productividad ?? [];
    const cumplimiento = (datos?.cumplimiento ?? []).map((m) => ({ ...m, pct: m.planificadas ? Math.round((m.ejecutadas * 100) / m.planificadas) : 0 }));
    const totalPlan = cumplimiento.reduce((n, m) => n + m.planificadas, 0);
    const totalEjec = cumplimiento.reduce((n, m) => n + m.ejecutadas, 0);
    const sinVisita = (datos?.cobertura ?? []).filter((c) => c.diasSinVisita == null || c.diasSinVisita > DIAS_SIN_VISITA).length;

    return (
        <div className="space-y-4">
            <div className="rounded-2xl bg-white p-4 flex flex-wrap items-end gap-3" style={{ border: `1px solid ${COLORS.border}` }}>
                <div className="w-48"><FieldLabel label="Tipo de gira">
                    <select value={filtros.tipo} onChange={set("tipo")} className={inputClass} style={inputStyle}>
                        <option value="">Todos</option>
                        {TIPOS.map(([v, t]) => <option key={v} value={v}>{t}</option>)}
                    </select>
                </FieldLabel></div>
                <div className="w-40"><FieldLabel label="Desde"><input type="date" value={filtros.desde} onChange={set("desde")} aria-invalid={rangoInvalido || undefined} className={inputClass} style={inputStyle} /></FieldLabel></div>
                <div className="w-40"><FieldLabel label="Hasta"><input type="date" value={filtros.hasta} onChange={set("hasta")} aria-invalid={rangoInvalido || undefined} className={inputClass} style={inputStyle} /></FieldLabel></div>
                <Button onClick={() => setFiltros(SIN_FILTROS)} disabled={!Object.values(filtros).some(Boolean)}>Limpiar</Button>
                <Button className="ml-auto" onClick={cargar} disabled={cargando || rangoInvalido} aria-label="Actualizar"><RefreshCw size={14} className={cargando ? "animate-spin" : ""} /></Button>
            </div>
            {rangoInvalido && <Notice tone="error">El rango de fechas ingresado no es válido. La fecha inicial no puede ser posterior a la final.</Notice>}
            {error && <Notice tone="error">{error}</Notice>}
            {!datos && !error && <p className="text-sm py-10 text-center" style={{ color: COLORS.muted }}>Cargando indicadores...</p>}

            {datos && (
                <div className="space-y-4" style={{ opacity: cargando ? 0.75 : 1, transition: "opacity .2s" }}>
                    <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
                        <Indicador titulo="Programadas hoy" valor={cuenta("Planificada")} icono={CalendarCheck} color={PALETA[1]} detalle="Giras del día por salir" />
                        <Indicador titulo="En curso" valor={cuenta("En curso")} icono={PlayCircle} color={PALETA[2]} detalle="Técnicos en campo ahora" />
                        <Indicador titulo="Cerradas hoy" valor={cuenta("Cerrada")} icono={Route} color={PALETA[0]} detalle="Giras del día ya validadas" />
                        <Indicador titulo="Clientes sin visita" valor={sinVisita} icono={MapPinned} color={sinVisita ? AVISO.atencion : PALETA[0]} detalle={`Más de ${DIAS_SIN_VISITA} días o nunca visitados`} />
                    </div>

                    <Tarjeta titulo="Giras de hoy" subtitulo="Programadas, en curso y cerradas"
                        tabla={{ columnas: ["Gira", "Estado", "Técnicos", "Boletas"], filas: hoy.map((g) => [g.nombre, g.estado, g.tecnicos, `${g.boletasCerradas}/${g.boletasTotales}`]) }}>
                        {hoy.length === 0 ? <SinDatos mensaje="No hay giras programadas para hoy." /> : (
                            <Tabla columnas={["Salida", "Gira", "Tipo", "Estado", "Técnicos", "Clientes", "Boletas cerradas"]}>
                                {hoy.map((g) => (
                                    <tr key={g.idGira} style={{ borderTop: `1px solid ${COLORS.border}` }}>
                                        <Celda>{hora(g.fechaInicio)}</Celda><Celda fuerte>{g.nombre}</Celda><Celda>{nombreTipoGira(g.tipo)}</Celda>
                                        <Celda><StatusBadge value={g.estado} /></Celda><Celda>{g.tecnicos}</Celda><Celda>{g.clientes}</Celda><Celda>{g.boletasCerradas} de {g.boletasTotales}</Celda>
                                    </tr>
                                ))}
                            </Tabla>
                        )}
                    </Tarjeta>

                    <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
                        <Tarjeta titulo="Productividad por técnico" subtitulo="Giras y clientes visitados en el periodo"
                            tabla={{ columnas: ["Técnico", "Giras", "Clientes visitados", "Boletas cerradas", "Minutos promedio"], filas: productividad.map((t) => [t.tecnico, t.giras, t.clientesVisitados, t.boletasCerradas, t.minutosPromedio ?? "—"]) }}>
                            {productividad.some((t) => t.giras || t.clientesVisitados) ? (
                                <Columnas apiladas={false} alto={230} datos={productividad.map((t) => ({ ...t, nombre: String(t.tecnico).split(" ").slice(0, 2).join(" ") }))} categoria="nombre"
                                    series={[{ key: "giras", label: "Giras", color: PALETA[1] }, { key: "clientesVisitados", label: "Clientes visitados", color: PALETA[0] }, { key: "boletasCerradas", label: "Boletas cerradas", color: PALETA[2] }]} />
                            ) : <SinDatos mensaje="No hay giras realizadas en el periodo." />}
                            <div className="mt-3 flex justify-end">{botonesExportar("giras-productividad")}</div>
                        </Tarjeta>

                        <Tarjeta titulo="Planificado contra ejecutado" subtitulo={`Cumplimiento del periodo: ${totalPlan ? Math.round((totalEjec * 100) / totalPlan) : 0} % (${totalEjec} de ${totalPlan})`}
                            tabla={{ columnas: ["Mes", "Planificadas", "Ejecutadas", "Cumplimiento"], filas: cumplimiento.map((m) => [mesCorto(m.mes), m.planificadas, m.ejecutadas, `${m.pct} %`]) }}>
                            {totalPlan > 0 ? (
                                <Columnas alto={230} datos={cumplimiento} categoria="mes" formatoEje={mesCorto} formatoTitulo={mesCorto}
                                    series={[{ key: "planificadas", label: "Planificadas", color: "#A9C9A4" }, { key: "ejecutadas", label: "Ejecutadas", color: PALETA[0] }]} />
                            ) : <SinDatos mensaje="No hay giras planificadas en el periodo." />}
                            <div className="mt-3 flex justify-end">{botonesExportar("giras-cumplimiento")}</div>
                        </Tarjeta>
                    </div>

                    <Tarjeta titulo="Historial de giras realizadas" subtitulo="Consulta de solo lectura">
                        {datos.historial.length === 0 ? <SinDatos mensaje="No hay giras realizadas en el periodo." /> : (
                            <Tabla columnas={["Fecha", "Gira", "Tipo", "Estado", "Técnicos", "Clientes", "Boletas cerradas", "Duración real"]}>
                                {datos.historial.map((g) => (
                                    <tr key={g.idGira} style={{ borderTop: `1px solid ${COLORS.border}` }}>
                                        <Celda>{fecha(g.fechaInicio)}</Celda><Celda fuerte>{g.nombre}</Celda><Celda>{nombreTipoGira(g.tipo)}</Celda><Celda><StatusBadge value={g.estado} /></Celda>
                                        <Celda>{g.tecnicos}</Celda><Celda>{g.clientes}</Celda><Celda>{g.boletasCerradas} de {g.boletasTotales}</Celda>
                                        <Celda>{g.minutosReales != null ? `${g.minutosReales} min${g.minutosEstimadosCierre ? ` (estimado ${g.minutosEstimadosCierre})` : ""}` : "—"}</Celda>
                                    </tr>
                                ))}
                            </Tabla>
                        )}
                        <div className="mt-3 flex justify-end">{botonesExportar("giras-historial")}</div>
                    </Tarjeta>

                    <Tarjeta titulo="Cobertura de visitas por cliente" subtitulo={`Los clientes que llevan más tiempo sin visita aparecen primero (alerta a los ${DIAS_SIN_VISITA} días)`}>
                        <Tabla columnas={["Cliente", "Última visita", "Días sin visita", "Visitas en el periodo"]}>
                            {datos.cobertura.map((c) => {
                                const alerta = c.diasSinVisita == null || c.diasSinVisita > DIAS_SIN_VISITA;
                                return (
                                    <tr key={c.idCliente} style={{ borderTop: `1px solid ${COLORS.border}` }}>
                                        <Celda fuerte>{c.cliente}</Celda><Celda>{fecha(c.ultimaVisita)}</Celda>
                                        <Celda>{alerta && <span className="inline-block w-2 h-2 rounded-full mr-2" style={{ backgroundColor: AVISO.atencion }} />}{c.diasSinVisita ?? "Sin visitas registradas"}</Celda>
                                        <Celda>{c.visitasPeriodo}</Celda>
                                    </tr>
                                );
                            })}
                        </Tabla>
                        <div className="mt-3 flex justify-end">{botonesExportar("giras-cobertura")}</div>
                    </Tarjeta>
                </div>
            )}
        </div>
    );
}
