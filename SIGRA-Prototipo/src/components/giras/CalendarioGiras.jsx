import { nombreTipoGira } from "./tiposGira";
import { useMemo, useState } from "react";
import { CalendarDays, ChevronLeft, ChevronRight, Users } from "lucide-react";
import { Button, FieldLabel } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";

function clave(fecha) {
    return `${fecha.getFullYear()}-${String(fecha.getMonth() + 1).padStart(2, "0")}-${String(fecha.getDate()).padStart(2, "0")}`;
}

function fechaInicial() {
    const partes = new Intl.DateTimeFormat("en-CA", { timeZone: "America/Costa_Rica", year: "numeric", month: "2-digit", day: "2-digit" }).formatToParts(new Date());
    const campos = Object.fromEntries(partes.map(parte => [parte.type, parte.value]));
    return new Date(Number(campos.year), Number(campos.month) - 1, Number(campos.day), 12);
}

export default function CalendarioGiras({ giras, tecnicos, onSeleccionar }) {
    const [fecha, setFecha] = useState(fechaInicial);
    const [vista, setVista] = useState("mes");
    const [tecnico, setTecnico] = useState("");
    const [diaSeleccionado, setDiaSeleccionado] = useState(() => clave(fechaInicial()));
    const dias = useMemo(() => {
        const primerDia = vista === "mes"
            ? new Date(fecha.getFullYear(), fecha.getMonth(), 1, 12)
            : new Date(fecha.getFullYear(), fecha.getMonth(), fecha.getDate() - fecha.getDay(), 12);
        const cantidad = vista === "mes" ? new Date(fecha.getFullYear(), fecha.getMonth() + 1, 0).getDate() : 7;
        const espacios = vista === "mes" ? primerDia.getDay() : 0;
        return [...Array(espacios).fill(null), ...Array.from({ length: cantidad }, (_, i) =>
            new Date(primerDia.getFullYear(), primerDia.getMonth(), primerDia.getDate() + i, 12))];
    }, [fecha, vista]);
    const hoy = clave(fechaInicial());
    const girasPorDia = new Map();
    for (const gira of giras) {
        if (gira.estado === "Cancelada") continue;
        const dia = gira.fechaInicio.slice(0, 10);
        const lista = girasPorDia.get(dia) ?? [];
        lista.push(gira);
        girasPorDia.set(dia, lista);
    }
    const diaActivo = dias.find(dia => dia && clave(dia) === diaSeleccionado) ?? dias.find(Boolean);
    const claveActiva = clave(diaActivo);
    const girasDelDia = girasPorDia.get(claveActiva) ?? [];
    const idsTecnicos = gira => (gira.tecnicosIds || "").split(",").map(id => id.trim());
    const asignados = new Set(girasDelDia.flatMap(idsTecnicos));
    const disponibles = tecnicos.filter(t => !asignados.has(String(t.id)));
    const ocupados = tecnicos.filter(t => asignados.has(String(t.id)));
    const fechaCorta = dia => dia.toLocaleDateString("es-CR", { day: "numeric", month: "short" });
    const periodo = vista === "mes"
        ? fecha.toLocaleDateString("es-CR", { month: "long", year: "numeric" })
        : [fechaCorta(dias[0]), fechaCorta(dias[6])].join(" – ");
    function cambiarPeriodo(delta) {
        setFecha(actual => vista === "mes"
            ? new Date(actual.getFullYear(), actual.getMonth() + delta, 1, 12)
            : new Date(actual.getFullYear(), actual.getMonth(), actual.getDate() + delta * 7, 12));
    }
    return <section className="space-y-4" aria-label="Calendario de giras">
        <div className="flex flex-wrap items-end justify-between gap-4 rounded-xl border border-gray-200 bg-white p-4">
            <div className="space-y-2">
                <div className="flex items-center gap-2">
                    <CalendarDays size={17} aria-hidden="true" style={{ color: COLORS.greenDark }} />
                    <h3 className="font-semibold capitalize" aria-live="polite">{periodo}</h3>
                </div>
                <div className="flex flex-wrap gap-2">
                    <Button aria-label="Período anterior" onClick={() => cambiarPeriodo(-1)}><ChevronLeft size={16} /></Button>
                    <Button aria-label="Período siguiente" onClick={() => cambiarPeriodo(1)}><ChevronRight size={16} /></Button>
                    <Button onClick={() => { setFecha(fechaInicial()); setDiaSeleccionado(hoy); }}>Hoy</Button>
                    <Button variant={vista === "mes" ? "primary" : "secondary"} aria-pressed={vista === "mes"} onClick={() => setVista("mes")}>Mes</Button>
                    <Button variant={vista === "semana" ? "primary" : "secondary"} aria-pressed={vista === "semana"} onClick={() => setVista("semana")}>Semana</Button>
                </div>
            </div>
            <div className="flex flex-wrap gap-3">
                <FieldLabel label="Ir a fecha">
                    <input className={inputClass} style={inputStyle} type="date" value={claveActiva} onChange={e => {
                        if (!e.target.value) return;
                        setDiaSeleccionado(e.target.value);
                        setFecha(new Date(e.target.value + "T12:00:00"));
                    }} />
                </FieldLabel>
                {tecnicos.length > 0 && <FieldLabel label="Técnico">
                    <select className={inputClass} style={inputStyle} value={tecnico} onChange={e => setTecnico(e.target.value)}>
                        <option value="">Todos los técnicos</option>
                        {tecnicos.map(t => <option key={t.id} value={t.id}>{t.nombre}</option>)}
                    </select>
                </FieldLabel>}
            </div>
        </div>
        <div className="grid items-start gap-4 2xl:grid-cols-[minmax(0,1fr)_16rem]">
            <div className="min-w-0 overflow-x-auto rounded-xl border border-gray-200 bg-white">
                <div className="grid min-w-[42rem] grid-cols-7">
                    {["Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb"].map(d => <div key={d} className="border-b border-gray-200 py-3 text-center text-xs font-semibold" style={{ background: COLORS.greenTint }}>{d}</div>)}
                    {dias.map((dia, indice) => {
                        if (!dia) return <div key={indice} className="min-h-24 border-b border-r border-gray-200 bg-gray-50" />;
                        const id = clave(dia);
                        const eventos = (girasPorDia.get(id) ?? []).toSorted((a, b) => a.fechaInicio.localeCompare(b.fechaInicio));
                        return <div key={id} className="min-h-24 border-b border-r border-gray-200 p-2" style={{ background: id === claveActiva ? "#F6FAF5" : COLORS.white }}>
                            <button type="button" aria-pressed={id === claveActiva} aria-current={id === hoy ? "date" : undefined}
                                aria-label={dia.toLocaleDateString("es-CR", { dateStyle: "full" })}
                                className="size-7 rounded-full text-sm font-semibold hover:bg-[#EAF6E8] focus-visible:outline-[#5EB453]"
                                style={id === claveActiva ? { background: COLORS.greenDark, color: COLORS.white } : undefined}
                                onClick={() => { setDiaSeleccionado(id); setFecha(dia); }}>{dia.getDate()}</button>
                            {eventos.map(g => <button type="button" key={g.idGira} onClick={() => onSeleccionar(g)}
                                className="mt-1 block w-full break-words rounded-md border-l-2 px-2 py-1.5 text-left text-xs hover:brightness-95 focus-visible:outline-[#5EB453]"
                                style={{
                                    background: g.tipo === "Express" ? COLORS.redTint : COLORS.greenTint,
                                    borderColor: g.tipo === "Express" ? COLORS.red : COLORS.green,
                                    opacity: tecnico && !idsTecnicos(g).includes(tecnico) ? 0.55 : 1,
                                }}>
                                <span className="block font-semibold">{g.fechaInicio.slice(11, 16)} · {g.nombre}</span>
                                <span className="block">{nombreTipoGira(g.tipo)}{g.tecnicos ? " · " + g.tecnicos : ""}</span>
                            </button>)}
                        </div>;
                    })}
                </div>
            </div>
            <aside className="space-y-3 rounded-xl border border-gray-200 bg-white p-4" aria-live="polite">
                <h3 className="flex items-center gap-2 font-semibold"><Users size={16} style={{ color: COLORS.greenDark }} /> Disponibilidad</h3>
                <p className="text-sm capitalize text-gray-600">{diaActivo.toLocaleDateString("es-CR", { dateStyle: "full" })}</p>
                {tecnicos.length > 0 ? <div className="grid gap-3 sm:grid-cols-2 2xl:grid-cols-1">
                    <div className="rounded-lg bg-[#F6FAF5] p-3"><h4 className="text-sm font-semibold">{disponibles.length} disponibles</h4><p className="mt-1 text-xs text-gray-600">{disponibles.map(t => t.nombre).join(", ") || "Ninguno"}</p></div>
                    <div className="rounded-lg bg-gray-50 p-3"><h4 className="text-sm font-semibold">{ocupados.length} asignados</h4><p className="mt-1 text-xs text-gray-600">{ocupados.map(t => t.nombre).join(", ") || "Ninguno"}</p></div>
                </div> : <p className="text-sm text-gray-600">{girasDelDia.length} giras en el día</p>}
            </aside>
        </div>
    </section>;
}
