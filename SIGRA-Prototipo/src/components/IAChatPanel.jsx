import { useEffect, useRef, useState } from "react";
import { RotateCcw, Sparkles, Send, X } from "lucide-react";
import { ApiError } from "../services/apiClient";
import { conversarAia } from "../services/aiaService";

const COLORS = {
    green: "#2F7D28",
    greenTint: "#EAF6E8",
    white: "#FFFFFF",
    charcoal: "#323232",
    muted: "#6E6E6E",
    border: "#E3E3E3",
    errorTint: "#FDECEA",
    error: "#B3261E",
};

const SALUDO = "Hola, soy el asistente de Radifax. Puedo consultar boletas, equipos, inventario, giras, técnicos y clientes según su permiso. ¿En qué le ayudo?";

// Preguntas de ejemplo: cada una se resuelve con una consulta real al sistema.
const SUGERIDAS = [
    "¿Qué boletas abiertas hay?",
    "¿Qué boletas no tienen técnico asignado?",
    "¿Qué técnicos están disponibles hoy?",
    "Dame un resumen del inventario",
];

const MAX_PREGUNTA = 1000;
const MAX_HISTORIAL = 10;

export default function IAChatPanel() {
    const [open, setOpen] = useState(false);
    const [messages, setMessages] = useState([{ role: "ai", text: SALUDO, inicial: true }]);
    const [input, setInput] = useState("");
    const [pensando, setPensando] = useState(false);
    const [idConversacion, setIdConversacion] = useState(null);
    const fin = useRef(null);

    useEffect(() => {
        fin.current?.scrollIntoView?.({ block: "end" });
    }, [messages, pensando, open]);

    function nuevaConversacion() {
        if (pensando) return;
        setMessages([{ role: "ai", text: SALUDO, inicial: true }]);
        setIdConversacion(null);
        setInput("");
    }

    async function send(text) {
        const value = (text ?? input).trim();
        if (!value || pensando) return;

        // El servidor no guarda la conversación: se le manda el contexto reciente (solo texto, sin saludo ni errores).
        const historial = messages
            .filter((m) => !m.inicial && !m.error)
            .slice(-MAX_HISTORIAL)
            .map((m) => ({ rol: m.role === "user" ? "usuario" : "asistente", texto: m.text }));

        setMessages((m) => [...m, { role: "user", text: value }]);
        setInput("");
        setPensando(true);
        try {
            const r = await conversarAia({ idConversacion, mensaje: value, historial });
            setIdConversacion(r.idConversacion);
            setMessages((m) => [...m, { role: "ai", text: r.respuesta }]);
        } catch (e) {
            const texto = e instanceof ApiError ? e.message : "No pude responder en este momento. Intente de nuevo.";
            setMessages((m) => [...m, { role: "ai", text: texto, error: true }]);
        } finally {
            setPensando(false);
        }
    }

    if (!open) {
        return (
            <button
                type="button"
                onClick={() => setOpen(true)}
                className="fixed bottom-6 right-6 z-40 w-14 h-14 rounded-full flex items-center justify-center"
                style={{ backgroundColor: COLORS.green, border: "none", boxShadow: "0 6px 18px rgba(94,180,83,0.45)" }}
                aria-label="Abrir asistente de Radifax"
            >
                <Sparkles size={22} color={COLORS.white} />
            </button>
        );
    }

    return (
        <div
            className="fixed bottom-6 right-6 z-40 w-96 rounded-2xl overflow-hidden flex flex-col"
            style={{ border: `1px solid ${COLORS.border}`, backgroundColor: COLORS.white, boxShadow: "0 16px 40px rgba(50,50,50,0.22)", maxHeight: "32rem" }}
        >
            <div className="flex items-center justify-between gap-2 px-5 py-3" style={{ borderBottom: `1px solid ${COLORS.border}`, backgroundColor: COLORS.greenTint }}>
                <div className="flex items-center gap-2">
                    <Sparkles size={16} color={COLORS.green} />
                    <span className="text-sm" style={{ color: COLORS.charcoal, fontWeight: 600 }}>
                        Asistente Radifax
                    </span>
                </div>
                <div className="flex items-center gap-3">
                    <button type="button" onClick={nuevaConversacion} disabled={pensando} aria-label="Nueva conversación" title="Nueva conversación" style={{ color: COLORS.muted }}>
                        <RotateCcw size={15} />
                    </button>
                    <button type="button" onClick={() => setOpen(false)} aria-label="Cerrar asistente" style={{ color: COLORS.muted }}>
                        <X size={17} />
                    </button>
                </div>
            </div>

            <div className="px-5 py-4 flex flex-col gap-3 overflow-y-auto" style={{ flex: 1 }}>
                {messages.map((m, i) => (
                    <div
                        key={i}
                        className={`max-w-[85%] px-4 py-2.5 rounded-2xl text-sm whitespace-pre-wrap ${m.role === "user" ? "self-end" : "self-start"}`}
                        style={{
                            backgroundColor: m.role === "user" ? COLORS.green : m.error ? COLORS.errorTint : COLORS.greenTint,
                            color: m.role === "user" ? COLORS.white : m.error ? COLORS.error : COLORS.charcoal,
                        }}
                    >
                        {m.text}
                    </div>
                ))}
                {pensando && (
                    <div className="max-w-[85%] px-4 py-2.5 rounded-2xl text-sm self-start" style={{ backgroundColor: COLORS.greenTint, color: COLORS.muted }} role="status">
                        Consultando...
                    </div>
                )}
                <div ref={fin} />
            </div>

            <div className="flex flex-wrap gap-2 px-5 pb-3">
                {SUGERIDAS.map((s) => (
                    <button
                        key={s}
                        type="button"
                        onClick={() => send(s)}
                        disabled={pensando}
                        className="px-3 py-1.5 rounded-full text-xs"
                        style={{ border: `1px solid ${COLORS.border}`, color: COLORS.muted, opacity: pensando ? 0.6 : 1 }}
                    >
                        {s}
                    </button>
                ))}
            </div>

            <form
                onSubmit={(e) => {
                    e.preventDefault();
                    send();
                }}
                className="flex items-center gap-2 px-5 py-3"
                style={{ borderTop: `1px solid ${COLORS.border}` }}
            >
                <input
                    aria-label="Pregunta para el asistente"
                    value={input}
                    onChange={(e) => setInput(e.target.value)}
                    maxLength={MAX_PREGUNTA}
                    disabled={pensando}
                    placeholder="Pregúntele algo al asistente..."
                    className="flex-1 px-3.5 py-2.5 rounded-lg text-sm outline-none"
                    style={{ border: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}
                />
                <button type="submit" disabled={pensando || !input.trim()} className="p-2.5 rounded-lg" style={{ backgroundColor: COLORS.green, border: "none", opacity: pensando || !input.trim() ? 0.6 : 1 }} aria-label="Enviar">
                    <Send size={16} color={COLORS.white} />
                </button>
            </form>
        </div>
    );
}
