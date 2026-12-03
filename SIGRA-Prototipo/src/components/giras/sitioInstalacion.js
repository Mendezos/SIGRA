export const sitioInstalacionInicial = {
    nombre: "", latitud: "", longitud: "", propiedad: "", resultadoCobertura: "",
    referenciaAnalisis: "", referenciaPermiso: "", historial: null,
};

export function sitioListoParaPlanificar(sitio) {
    return sitio.historial !== null && sitio.nombre.trim() && sitio.propiedad &&
        (sitio.historial.length > 0 || (sitio.resultadoCobertura === "Favorable" && sitio.referenciaAnalisis.trim()));
}
