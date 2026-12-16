import { Fragment, useState } from "react";
import {
    Calendar, Wallet, IdCard, Mail, MapPin, Phone, ShieldCheck, UserRound, Hash, FileText, Tag, Activity, KeyRound,
} from "lucide-react";
import Modal from "./Modal";
import { inputClass as claseCampo, inputStyle as estiloCampo } from "./uiTheme";
import { EQUIPMENT_MODELS } from "../data/modules";

const COLORS = {
    green: "#2F7D28",
    greenDark: "#266A21",
    greenTint: "#EAF6E8",
    white: "#FFFFFF",
    charcoal: "#323232",
    muted: "#6E6E6E",
    border: "#E3E3E3",
    red: "#C0392B",
};

function inputClass() {
    return claseCampo;
}

// Ícono sugerido para cada campo según su tipo o su nombre; un campo puede fijarlo con la propiedad icon.
function iconoDeCampo(f) {
    if (f.icon === null) return null;
    if (f.icon) return f.icon;
    const clave = `${f.key} ${f.label ?? ""}`.toLowerCase();
    if (f.type === "email" || /correo|email/.test(clave)) return Mail;
    if (f.type === "tel" || /tel[eé]fono|celular/.test(clave)) return Phone;
    if (f.type === "date" || /fecha/.test(clave)) return Calendar;
    if (f.type === "password" || /contrase/.test(clave)) return KeyRound;
    if (/c[eé]dula/.test(clave)) return IdCard;
    if (/direcci|ubicaci|zona/.test(clave)) return MapPin;
    if (/salario|monto|costo|precio/.test(clave)) return Wallet;
    if (/\brol\b/.test(clave)) return ShieldCheck;
    if (/estado/.test(clave)) return Activity;
    if (/nombre|contacto|vendedor|responsable/.test(clave)) return UserRound;
    if (f.type === "textarea" || /motivo|descripci|observ|nota/.test(clave)) return FileText;
    if (f.type === "number" || /cantidad|serie|n[uú]mero/.test(clave)) return Hash;
    if (f.type === "select") return Tag;
    return null;
}

function parseSummary(summary) {
    if (!summary) return [];

    try {
        const parts = summary
            .split(";")
            .map((p) => p.trim())
            .filter(Boolean);

        return parts.map((p, i) => {
            const [head, seriesPart] = p.split("—").map((s) => s.trim());
            const match = head.match(/^(\d+)\s+(.+)$/);
            const cantidad = match ? match[1] : "1";
            const modelo = match ? match[2] : head;
            const series = seriesPart
                ? seriesPart.split(",").map((s) => s.trim()).filter(Boolean)
                : [];

            return { key: `${i}-${modelo}`, modelo, cantidad, series };
        });
    } catch {
        return [];
    }
}

function buildSummary(lines) {
    return lines
        .filter((l) => l.modelo && Number(l.cantidad) > 0)
        .map((l) => {
            const seriesText = l.series.filter(Boolean).join(", ");
            return `${l.cantidad} ${l.modelo}${seriesText ? ` — ${seriesText}` : ""}`;
        })
        .join("; ");
}

function EquipmentModal({ open, initialSummary, onClose, onSave }) {
    const [lines, setLines] = useState(() => {
        const parsed = parseSummary(initialSummary);

        return parsed.length
            ? parsed
            : [{
                key: "0",
                modelo: EQUIPMENT_MODELS[0].modelo,
                cantidad: "1",
                series: [""],
            }];
    });

    function updateLine(key, patch) {
        setLines((ls) =>
            ls.map((l) => (l.key === key ? { ...l, ...patch } : l))
        );
    }

    function setCantidad(key, cantidadRaw) {
        const cantidad = cantidadRaw.replace(/[^0-9]/g, "");

        setLines((ls) =>
            ls.map((l) => {
                if (l.key !== key) return l;

                const n = Math.max(0, Number(cantidad || 0));
                const series = Array.from(
                    { length: n },
                    (_, i) => l.series[i] ?? ""
                );

                return { ...l, cantidad, series };
            })
        );
    }

    function setSerie(key, index, value) {
        setLines((ls) =>
            ls.map((l) => {
                if (l.key !== key) return l;

                const series = [...l.series];
                series[index] = value;

                return { ...l, series };
            })
        );
    }

    function addLine() {
        setLines((ls) => [
            ...ls,
            {
                key: `${Date.now()}`,
                modelo: EQUIPMENT_MODELS[0].modelo,
                cantidad: "1",
                series: [""],
            },
        ]);
    }

    function removeLine(key) {
        setLines((ls) => ls.filter((l) => l.key !== key));
    }

    return (
        <Modal
            open={open}
            onClose={onClose}
            title="Equipos incluidos en el contrato"
            subtitle="Indique el modelo, la cantidad y el número de serie de cada equipo."
            width="max-w-xl"
        >
            <div className="flex flex-col gap-5 mb-6">
                {lines.map((line) => (
                    <div
                        key={line.key}
                        className="rounded-xl p-4"
                        style={{ border: `1px solid ${COLORS.border}` }}
                    >
                        <div className="grid grid-cols-2 gap-3 mb-3">
                            <label className="block">
                                <span
                                    className="block text-[11px] uppercase tracking-wide mb-1"
                                    style={{ color: COLORS.muted, fontWeight: 600 }}
                                >
                                    Modelo
                                </span>
                                <select
                                    value={line.modelo}
                                    onChange={(e) =>
                                        updateLine(line.key, { modelo: e.target.value })
                                    }
                                    className={inputClass()}
                                    style={estiloCampo}
                                >
                                    {EQUIPMENT_MODELS.map((m) => (
                                        <option key={m.modelo} value={m.modelo}>
                                            {m.modelo} ({m.tipo})
                                        </option>
                                    ))}
                                </select>
                            </label>

                            <label className="block">
                                <span
                                    className="block text-[11px] uppercase tracking-wide mb-1"
                                    style={{ color: COLORS.muted, fontWeight: 600 }}
                                >
                                    Cantidad
                                </span>
                                <input
                                    type="number"
                                    min="0"
                                    value={line.cantidad}
                                    onChange={(e) =>
                                        setCantidad(line.key, e.target.value)
                                    }
                                    className={inputClass()}
                                    style={estiloCampo}
                                />
                            </label>
                        </div>

                        {line.series.length > 0 && (
                            <div className="grid grid-cols-2 gap-2 mb-2">
                                {line.series.map((s, i) => (
                                    <input
                                        key={i}
                                        value={s}
                                        onChange={(e) =>
                                            setSerie(line.key, i, e.target.value)
                                        }
                                        placeholder={`Serie del equipo ${i + 1}`}
                                        className={inputClass()}
                                        style={estiloCampo}
                                    />
                                ))}
                            </div>
                        )}

                        {lines.length > 1 && (
                            <button
                                type="button"
                                onClick={() => removeLine(line.key)}
                                className="text-xs mt-1"
                                style={{ color: COLORS.red }}
                            >
                                Quitar este modelo
                            </button>
                        )}
                    </div>
                ))}

                <button
                    type="button"
                    onClick={addLine}
                    className="self-start px-3.5 py-2 rounded-lg text-xs"
                    style={estiloCampo}
                >
                    + Agregar otro modelo
                </button>
            </div>

            <div className="flex items-center justify-end gap-3">
                <button
                    type="button"
                    onClick={onClose}
                    className="px-4 py-2.5 rounded-lg text-sm"
                    style={{ color: COLORS.muted }}
                >
                    Cancelar
                </button>
                <button
                    type="button"
                    onClick={() => onSave(buildSummary(lines))}
                    className="px-5 py-2.5 rounded-lg text-sm font-medium"
                    style={{
                        backgroundColor: COLORS.green,
                        color: COLORS.white,
                        border: "none",
                    }}
                >
                    Guardar equipos
                </button>
            </div>
        </Modal>
    );
}

function EquipmentField({ value, onChange }) {
    const [open, setOpen] = useState(false);

    return (
        <div>
            <div
                className="rounded-lg px-3.5 py-2.5 text-sm mb-2"
                style={{
                    border: `1px solid ${COLORS.border}`,
                    color: value ? COLORS.charcoal : COLORS.muted,
                }}
            >
                {value || "Sin equipos definidos todavía."}
            </div>
            <button
                type="button"
                onClick={() => setOpen(true)}
                className="px-3.5 py-2 rounded-lg text-xs"
                style={estiloCampo}
            >
                Gestionar equipos incluidos
            </button>
            <EquipmentModal
                open={open}
                initialSummary={value}
                onClose={() => setOpen(false)}
                onSave={(summary) => {
                    onChange(summary);
                    setOpen(false);
                }}
            />
        </div>
    );
}

function MultiSelectField({ options, value, onChange }) {
    const selected = value
        ? value.split(",").map((v) => v.trim()).filter(Boolean)
        : [];

    function toggle(option) {
        const next = selected.includes(option)
            ? selected.filter((v) => v !== option)
            : [...selected, option];

        onChange(next.join(", "));
    }

    return (
        <div
            className="rounded-lg p-3 max-h-40 overflow-y-auto"
            style={{ border: `1px solid ${COLORS.border}` }}
        >
            {options.map((option) => (
                <label
                    key={option}
                    className="flex items-center gap-2 py-1 text-sm"
                    style={{ color: COLORS.charcoal }}
                >
                    <input
                        type="checkbox"
                        checked={selected.includes(option)}
                        onChange={() => toggle(option)}
                        style={{ accentColor: COLORS.green }}
                    />
                    {option}
                </label>
            ))}
        </div>
    );
}

function EquipmentSummaryField({
    value,
    onChange,
    onValidityChange,
}) {
    const tipos = [
        "Radio portátil",
        "Repetidora",
    ];
    const text = String(value ?? "").trim();
    const initialLines = text === "—" || !text
        ? []
        : text.split(";").flatMap((part) =>
            part.split(",").map((fragment) => {
                const match = fragment.trim().match(/^(\d+)\s+(.+)$/);
                const tipoTexto = match?.[2] ?? "";

                return {
                    cantidad: match?.[1] ?? "",
                    tipo: /repetidora/i.test(tipoTexto)
                        ? "Repetidora"
                        : "Radio portátil",
                };
            })
        );
        const [lines, setLines] = useState(initialLines);

    function serialize(nextLines) {
        return nextLines.length > 0
            ? nextLines
                .filter((line) => line.cantidad && line.tipo)
                .map((line) => `${line.cantidad} ${line.tipo}`)
                .join("; ")
            : "—";
    }

    function updateLines(nextLines) {
        setLines(nextLines);
        const incomplete = nextLines.some(
            (line) =>
                !line.tipo ||
                !line.cantidad ||
                Number(line.cantidad) <= 0
        );
        const duplicate = new Set(
            nextLines.map((line) => line.tipo).filter(Boolean)
        ).size !== nextLines.filter((line) => line.tipo).length;

        const nextError = incomplete
            ? "Cada equipo agregado debe tener una cantidad mayor a 0 y un tipo."
            : duplicate
                ? "No puede agregar el mismo tipo de equipo más de una vez."
                : "";

        onValidityChange(nextError);
        onChange(serialize(nextLines));
    }

    function addLine() {
        if (lines.length >= tipos.length) return;
        const nextLines = [...lines, { cantidad: "", tipo: "" }];
        setLines(nextLines);
        onChange(serialize(nextLines));
    }

    function removeLine(index) {
        updateLines(lines.filter((_, lineIndex) => lineIndex !== index));
    }

    function updateLine(index, patch) {
        updateLines(
            lines.map((line, lineIndex) =>
                lineIndex === index
                    ? { ...line, ...patch }
                    : line
            )
        );
    }

    return (
        <div className="space-y-3">
            {lines.map((line, index) => {
                const selectedTypes = lines
                    .filter((_, lineIndex) => lineIndex !== index)
                    .map((otherLine) => otherLine.tipo);

                return (
                    <div
                        key={index}
                        className="grid grid-cols-[minmax(0,1fr)_minmax(0,2fr)_auto] gap-3 items-center"
                    >
                        <input
                            type="number"
                            min="1"
                            value={line.cantidad}
                            onChange={(event) =>
                                updateLine(index, {
                                    cantidad: event.target.value,
                                })
                            }
                            placeholder="Cantidad"
                            className={inputClass()}
                            style={estiloCampo}
                        />
                        <select
                            value={line.tipo}
                            onChange={(event) =>
                                updateLine(index, {
                                    tipo: event.target.value,
                                })
                            }
                            className={inputClass()}
                            style={estiloCampo}
                        >
                            <option value="">Seleccionar tipo...</option>
                            {tipos
                                .filter(
                                    (opcion) =>
                                        !selectedTypes.includes(opcion) ||
                                        opcion === line.tipo
                                )
                                .map((opcion) => (
                                    <option key={opcion} value={opcion}>
                                        {opcion}
                                    </option>
                                ))}
                        </select>
                        <button
                            type="button"
                            onClick={() => removeLine(index)}
                            className="px-3 py-2 rounded-lg text-sm"
                            style={{
                                color: COLORS.red,
                                border: `1px solid ${COLORS.border}`,
                            }}
                        >
                            Quitar
                        </button>
                    </div>
                );
            })}

            {lines.length < tipos.length && (
                <button
                    type="button"
                    onClick={addLine}
                    className="px-3.5 py-2 rounded-lg text-sm"
                    style={{
                        color: COLORS.greenDark,
                        border: `1px solid ${COLORS.green}`,
                    }}
                >
                    + Añadir equipo
                </button>
            )}

        </div>
    );
}

export default function RecordForm({
    fields,
    initialValues = {},
    onSubmit,
    onCancel,
    submitLabel = "Guardar",
    disabled = false,
}) {
    const [values, setValues] = useState(() => {
        const base = {};

        fields.forEach((f) => {
            base[f.key] = initialValues[f.key] ?? "";
        });

        return base;
    });
    const [customErrors, setCustomErrors] = useState({});

    function update(key, val) {
        setValues((v) => ({ ...v, [key]: val }));
    }

    function handleSubmit(e) {
        e.preventDefault();
        if (disabled) return;
        if (Object.values(customErrors).some(Boolean)) return;
        onSubmit(values);
    }

    return (
        <form onSubmit={handleSubmit}>
            <fieldset disabled={disabled}>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-x-6 gap-y-5 mb-6">
                    {fields.map((f, indice) => {
                        const Icono = iconoDeCampo(f);
                        const ancho = f.type === "textarea" || f.type === "equipment" || f.type === "equipmentSummary" || f.type === "multiselect";
                        const nuevaSeccion = f.section && f.section !== fields[indice - 1]?.section;
                        const conIcono = Icono && !["equipment", "equipmentSummary", "multiselect"].includes(f.type);

                        return (
                            <Fragment key={f.key}>
                                {nuevaSeccion && (
                                    <h3
                                        className="sm:col-span-2 flex items-center gap-2 text-xs uppercase tracking-wide -mb-1"
                                        style={{ color: COLORS.greenDark, fontWeight: 600 }}
                                    >
                                        <span className="inline-block w-1 h-3.5 rounded-full" style={{ backgroundColor: COLORS.green }} />
                                        {f.section}
                                    </h3>
                                )}
                                <label className={ancho ? "sm:col-span-2 block" : "block"}>
                                    <span
                                        className="block text-[11px] uppercase tracking-wide mb-1"
                                        style={{ color: COLORS.muted, fontWeight: 600 }}
                                    >
                                        {f.label}
                                        {f.required && <span style={{ color: COLORS.red }}> *</span>}
                                    </span>

                                    <span className="relative block">
                                        {conIcono && (
                                            <Icono
                                                size={16}
                                                className={`absolute left-3 pointer-events-none ${f.type === "textarea" ? "top-3.5" : "top-1/2 -translate-y-1/2"}`}
                                                style={{ color: COLORS.greenDark }}
                                            />
                                        )}
                                    {f.type === "select" ? (
                                        <select
                                            value={values[f.key]}
                                            onChange={(e) => update(f.key, e.target.value)}
                                            required={f.required}
                                            className={inputClass()}
                                            style={conIcono ? { ...estiloCampo, paddingLeft: 38 } : estiloCampo}
                                        >
                                            <option value="" disabled>
                                                Seleccionar...
                                            </option>
                                            {f.options.map((option) => {
                                                const value = typeof option === "object"
                                                    ? option.value
                                                    : option;
                                                const label = typeof option === "object"
                                                    ? option.label
                                                    : option;

                                                return (
                                                    <option key={value} value={value}>
                                                        {label}
                                                    </option>
                                                );
                                            })}
                                        </select>
                                    ) : f.type === "textarea" ? (
                                        <textarea
                                            value={values[f.key]}
                                            onChange={(e) => update(f.key, e.target.value)}
                                            required={f.required}
                                            maxLength={f.maxLength}
                                            rows={3}
                                            className={inputClass()}
                                            style={conIcono ? { ...estiloCampo, paddingLeft: 38 } : estiloCampo}
                                        />
                                    ) : f.type === "equipment" ? (
                                        <EquipmentField
                                            value={values[f.key]}
                                            onChange={(v) => update(f.key, v)}
                                        />
                                    ) : f.type === "equipmentSummary" ? (
                                        <EquipmentSummaryField
                                            value={values[f.key]}
                                            onChange={(v) => update(f.key, v)}
                                            onValidityChange={(message) =>
                                                setCustomErrors((current) => ({
                                                    ...current,
                                                    [f.key]: message,
                                                }))
                                            }
                                        />
                                    ) : f.type === "multiselect" ? (
                                        <MultiSelectField
                                            options={f.options}
                                            value={values[f.key]}
                                            onChange={(v) => update(f.key, v)}
                                        />
                                    ) : (
                                        <input
                                            type={f.type || "text"}
                                            value={values[f.key]}
                                            onChange={(e) => update(f.key, e.target.value)}
                                            required={f.required}
                                            min={f.min}
                                            max={f.max}
                                            step={f.step}
                                            maxLength={f.maxLength}
                                            className={inputClass()}
                                            style={conIcono ? { ...estiloCampo, paddingLeft: 38 } : estiloCampo}
                                        />
                                    )}
                                    {f.hint && (
                                        <p className="text-xs mt-1" style={{ color: COLORS.muted }}>
                                            {f.hint}
                                        </p>
                                    )}
                                    {customErrors[f.key] && (
                                        <p className="text-xs mt-1" style={{ color: COLORS.red }}>
                                            {customErrors[f.key]}
                                        </p>
                                    )}
                                    </span>
                                </label>
                            </Fragment>
                        );
                    })}
                </div>

                <div className="flex items-center justify-end gap-3 pt-4" style={{ borderTop: `1px solid ${COLORS.border}` }}>
                    <button
                        type="button"
                        onClick={onCancel}
                        className="px-4 py-2.5 rounded-lg text-sm"
                        style={{ color: COLORS.muted }}
                    >
                        Cancelar
                    </button>
                    <button
                        type="submit"
                        className="px-5 py-2.5 rounded-lg text-sm font-medium"
                        style={{
                            backgroundColor: COLORS.green,
                            color: COLORS.white,
                            border: "none",
                        }}
                    >
                        {submitLabel}
                    </button>
                </div>
            </fieldset>
        </form>
    );
}