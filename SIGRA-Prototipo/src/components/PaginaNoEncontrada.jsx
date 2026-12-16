import { useEffect, useRef } from "react";
import { Compass, Home } from "lucide-react";
import { Button } from "./ui";
import { COLORS } from "./uiTheme";

/** Página para direcciones que no existen en el portal: lo avisa y ofrece volver al inicio. */
export default function PaginaNoEncontrada({ ruta, onVolver }) {
    const titulo = useRef(null);

    // El foco va al título para que los lectores de pantalla anuncien el cambio de página.
    useEffect(() => {
        document.title = "Página no encontrada · SIGRA";
        titulo.current?.focus();
        return () => { document.title = "SIGRA · Radifax"; };
    }, []);

    return (
        <main className="flex-1 min-w-0 overflow-y-auto">
            <div className="max-w-xl mx-auto px-5 pt-28 md:pt-24 pb-28 text-center">
                <div className="mx-auto mb-6 w-16 h-16 rounded-2xl flex items-center justify-center" style={{ backgroundColor: COLORS.greenTint }} aria-hidden="true">
                    <Compass size={30} color={COLORS.green} />
                </div>
                <p className="text-sm font-semibold tracking-widest" style={{ color: COLORS.green }}>ERROR 404</p>
                <h1 ref={titulo} tabIndex={-1} className="text-2xl md:text-3xl mt-2 outline-none" style={{ color: COLORS.charcoal, fontWeight: 700 }}>
                    Página no encontrada
                </h1>
                <p className="text-sm mt-3" style={{ color: COLORS.muted }}>
                    La dirección <code className="px-1.5 py-0.5 rounded break-all" style={{ backgroundColor: "#F3F4F3", color: COLORS.charcoal }}>{ruta}</code> no
                    existe en SIGRA. Puede que el enlace esté mal escrito o que la página se haya movido.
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
