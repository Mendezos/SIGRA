// A dónde lleva cada alerta o pendiente, y el texto de su enlace.
export function destinoAlerta(a) {
    if (a.entidad === "boleta") return { moduleId: "tickets", id: a.idEntidad };
    if (a.entidad === "seguimiento") return { moduleId: "crm", tab: "agenda", id: a.idEntidad };
    if (a.entidad === "frecuencia") return { moduleId: "frecuencias" };
    if (a.entidad === "categoria") return { moduleId: "inventario" };
    if (a.entidad === "equipo") return { moduleId: "alquiler" };
    return { moduleId: "contratos" };
}

export const ENLACE_ALERTA = {
    boleta: "Ver boleta", seguimiento: "Ver seguimiento", frecuencia: "Ver frecuencias",
    categoria: "Ver inventario", equipo: "Ver alquileres", contrato: "Ver contrato", factura: "Ver factura",
};
