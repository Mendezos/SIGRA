import BrandLogo from "../BrandLogo";
import StatusBadge from "../StatusBadge";
import { COLORS } from "../uiTheme";

// Piezas para mostrar facturas y notas de crédito como el documento que son, no como una lista de campos.
export function Hoja({ tipo, numero, estado, fecha, children }) {
    return (
        <article className="rounded-2xl overflow-hidden bg-white" style={{ border: `1px solid ${COLORS.border}`, boxShadow: "0 10px 30px rgba(25,35,25,0.07)" }}>
            <div style={{ height: 6, backgroundColor: COLORS.greenDark }} />
            <header className="flex flex-wrap items-start justify-between gap-4 px-6 pt-5 pb-4">
                <div>
                    <BrandLogo compact />
                    <p className="text-xs mt-1" style={{ color: COLORS.muted }}>Radifax S.A. · Radiocomunicación</p>
                </div>
                <div className="text-right">
                    <p className="text-[11px] uppercase tracking-widest" style={{ color: COLORS.muted }}>{tipo}</p>
                    <p className="text-xl" style={{ color: COLORS.charcoal, fontWeight: 700 }}>{numero}</p>
                    <p className="text-xs mb-2" style={{ color: COLORS.muted }}>Emitida el {fecha}</p>
                    <StatusBadge value={estado} />
                </div>
            </header>
            <div className="px-6 pb-6 space-y-5">{children}</div>
        </article>
    );
}

export function Partes({ items }) {
    return (
        <dl className="grid grid-cols-1 sm:grid-cols-3 gap-4 rounded-xl px-4 py-3" style={{ backgroundColor: "#F6FAF5" }}>
            {items.map((i) => (
                <div key={i.label} className="min-w-0">
                    <dt className="text-[11px] uppercase tracking-wide" style={{ color: COLORS.muted }}>{i.label}</dt>
                    <dd className="text-sm break-words" style={{ color: COLORS.charcoal, fontWeight: 600 }}>{i.value || "Sin registro"}</dd>
                </div>
            ))}
        </dl>
    );
}

export function Totales({ filas, total }) {
    return (
        <dl className="ml-auto w-full max-w-xs text-sm space-y-1.5">
            {filas.map((f) => (
                <div key={f.label} className="flex justify-between gap-4" style={{ color: COLORS.muted }}>
                    <dt>{f.label}</dt><dd className="tabular-nums">{f.value}</dd>
                </div>
            ))}
            <div className="flex justify-between gap-4 rounded-lg px-3 py-2.5" style={{ backgroundColor: COLORS.greenTint, color: COLORS.charcoal }}>
                <dt style={{ fontWeight: 700 }}>{total.label}</dt>
                <dd className="text-lg tabular-nums" style={{ fontWeight: 700 }}>{total.value}</dd>
            </div>
        </dl>
    );
}

// Cifras del encabezado de un listado.
export function Resumen({ items }) {
    return (
        <div className="grid grid-cols-2 lg:grid-cols-4 gap-3 mb-5">
            {items.map((i) => (
                <div key={i.label} className="rounded-2xl bg-white p-4" style={{ border: `1px solid ${COLORS.border}`, borderTop: `3px solid ${i.color ?? COLORS.greenDark}` }}>
                    <p className="text-xs" style={{ color: COLORS.muted }}>{i.label}</p>
                    <p className="text-2xl mt-1 tabular-nums" style={{ color: COLORS.charcoal, fontWeight: 700 }}>{i.value}</p>
                    {i.detalle && <p className="text-xs mt-1" style={{ color: COLORS.muted }}>{i.detalle}</p>}
                </div>
            ))}
        </div>
    );
}
