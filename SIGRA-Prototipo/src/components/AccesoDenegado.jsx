import { useEffect, useRef } from "react";
import { Home, ShieldX } from "lucide-react";
import { Button } from "./ui";
import { COLORS } from "./uiTheme";

/** Página para un módulo que el rol no puede abrir: lo explica y ofrece volver al inicio, nunca queda en blanco. */
export default function AccesoDenegado({ modulo, onVolver }) {
    const titulo = useRef(null);

    // El foco va al título para que los lectores de pantalla anuncien el cambio de página.
    useEffect(() => {
        document.title = "Acceso denegado · SIGRA";
        titulo.current?.focus();
        return () => { document.title = "SIGRA · Radifax"; };
    }, []);

    return (
        <main className="flex-1 min-w-0 overflow-y-auto">
            <div className="max-w-xl mx-auto px-5 pt-28 md:pt-24 pb-28 text-center">
                <div className="mx-auto mb-6 w-16 h-16 rounded-2xl flex items-center justify-center" style={{ backgroundColor: "#FDECEA" }} aria-hidden="true">
                    <ShieldX size={30} color="#B42318" />
                </div>
                <p className="text-sm font-semibold tracking-widest" style={{ color: "#B42318" }}>ERROR 403</p>
                <h1 ref={titulo} tabIndex={-1} className="text-2xl md:text-3xl mt-2 outline-none" style={{ color: COLORS.charcoal, fontWeight: 700 }}>
                    Acceso denegado
                </h1>
                <p className="text-sm mt-3" style={{ color: COLORS.muted }}>
                    Su rol no tiene permiso para abrir {modulo ? <>el módulo <strong style={{ color: COLORS.charcoal }}>{modulo}</strong></> : "esta página"}.
                    Si necesita usarlo, solicite el acceso al administrador del sistema.
                </p>
                <div className="mt-8 flex justify-center">
                    <Button variant="primary" onClick={onVolver}>
                        <span className="inline-flex items-center gap-2"><Home size={15} /> Volver al inicio</span>
                    </Button>
                </div>
            </div>
        </main>
    );
}
