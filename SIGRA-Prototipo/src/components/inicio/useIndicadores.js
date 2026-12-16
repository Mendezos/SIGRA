import { useEffect, useState } from "react";
import { obtenerInicio } from "../../services/inicioService";

// Indicadores reales del sistema (GET /inicio). Mientras no llegan, o si fallan, quedan en null.
export function useIndicadores(activo = true, version = 0) {
    const [estado, setEstado] = useState({ datos: null, error: "" });
    useEffect(() => {
        if (!activo) return undefined;
        let vivo = true;
        obtenerInicio()
            .then((datos) => vivo && setEstado({ datos, error: "" }))
            .catch((e) => vivo && setEstado({ datos: null, error: e.message }));
        return () => { vivo = false; };
    }, [activo, version]);
    return estado;
}

export const colones = (n) => "₡" + Math.round(n).toLocaleString("es-CR");
