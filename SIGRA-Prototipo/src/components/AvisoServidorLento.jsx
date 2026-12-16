import { useEffect, useState } from "react";

// Aviso mientras el servidor tarda en responder (por ejemplo, la primera petición después de un rato sin uso).
export default function AvisoServidorLento() {
    const [lento, setLento] = useState(false);
    useEffect(() => {
        const alCambiar = (e) => setLento(e.detail);
        window.addEventListener("sigra:servidor-lento", alCambiar);
        return () => window.removeEventListener("sigra:servidor-lento", alCambiar);
    }, []);
    if (!lento) return null;
    return (
        <div
            role="status"
            className="fixed bottom-4 left-1/2 -translate-x-1/2 z-[70] max-w-md w-[calc(100%-2rem)] px-4 py-3 rounded-xl text-sm shadow-lg"
            style={{ backgroundColor: "#FFF8E6", color: "#323232", border: "1px solid #E0B44C" }}
        >
            El sistema está iniciando después de un tiempo sin uso. La respuesta puede tardar hasta un minuto; no cierre ni recargue la página.
        </div>
    );
}
