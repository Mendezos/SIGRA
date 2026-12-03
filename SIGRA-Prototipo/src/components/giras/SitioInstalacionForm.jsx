import { useState } from "react";
import { MapPin } from "lucide-react";
import { Button, FieldLabel, Notice } from "../ui";
import { inputClass, inputStyle } from "../uiTheme";
import { consultarHistorialSitioGira } from "../../services/girasService";

export const sitioInstalacionInicial = {
    nombre: "", latitud: "", longitud: "", propiedad: "", resultadoCobertura: "",
    referenciaAnalisis: "", referenciaPermiso: "", historial: null,
};

export function sitioListoParaPlanificar(sitio) {
    return sitio.historial !== null && sitio.nombre.trim() && sitio.propiedad &&
        (sitio.historial.length > 0 || (sitio.resultadoCobertura === "Favorable" && sitio.referenciaAnalisis.trim()));
}

export default function SitioInstalacionForm({ sitio, onChange, guardando }) {
    const [consultando, setConsultando] = useState(false);
    const [error, setError] = useState("");
    const bloqueado = consultando || guardando;
    const puntoValido = sitio.latitud !== "" && sitio.longitud !== "" &&
        Math.abs(Number(sitio.latitud)) <= 90 && Math.abs(Number(sitio.longitud)) <= 180;

    function cambiarCoordenada(campo, valor) {
        setError("");
        onChange({ ...sitioInstalacionInicial, latitud: sitio.latitud, longitud: sitio.longitud, [campo]: valor });
    }

    async function consultar() {
        setConsultando(true);
        setError("");
        try {
            const historial = await consultarHistorialSitioGira(sitio.latitud, sitio.longitud);
            const anterior = historial[0];
            onChange({
                ...sitio, historial,
                nombre: anterior?.nombreSitio ?? sitio.nombre,
                propiedad: anterior?.propiedadRadifax == null ? sitio.propiedad :
                    (anterior.propiedadRadifax ? "radifax" : "tercero"),
            });
        } catch (err) {
            setError(err.message);
        } finally {
            setConsultando(false);
        }
    }

    return <fieldset disabled={bloqueado} className="space-y-4 rounded-xl border border-gray-200 p-4">
        <legend className="flex items-center gap-2 px-1 text-sm font-semibold">
            <MapPin size={16} aria-hidden="true" /> Sitio de instalación
        </legend>
        <div className="grid gap-3 sm:grid-cols-2">
            <FieldLabel label="Latitud">
                <input type="number" inputMode="decimal" step="any" min="-90" max="90" required
                    className={inputClass} style={inputStyle} value={sitio.latitud} onChange={e => cambiarCoordenada("latitud", e.target.value)} />
            </FieldLabel>
            <FieldLabel label="Longitud">
                <input type="number" inputMode="decimal" step="any" min="-180" max="180" required
                    className={inputClass} style={inputStyle} value={sitio.longitud} onChange={e => cambiarCoordenada("longitud", e.target.value)} />
            </FieldLabel>
        </div>
        <Button disabled={bloqueado || !puntoValido} onClick={consultar}>
            {consultando ? "Consultando…" : "Consultar historial del punto"}
        </Button>
        {error && <Notice tone="error">{error}</Notice>}
        {sitio.historial?.length > 0 && <section className="space-y-2 rounded-lg bg-[#F6FAF5] p-3 text-sm">
            <h3 className="font-semibold">Instalaciones previas en este punto</h3>
            <ul className="space-y-1">
                {sitio.historial.map(g => <li key={g.idGira ? `gira-${g.idGira}` : `equipo-${g.idEquipo}`}>
                    {g.idGira ? `GIR-${g.idGira} · ${g.nombreGira}` : `Ficha de repetidora ${g.idEquipo} · ${g.nombreSitio}`}
                    {" · "}{new Date(`${g.fechaAntecedente.slice(0, 10)}T12:00:00Z`).toLocaleDateString("es-CR", { timeZone: "America/Costa_Rica" })}
                </li>)}
            </ul>
        </section>}
        {sitio.historial?.length === 0 && <div className="space-y-3">
            <p className="text-sm text-gray-600">No hay instalaciones previas aquí. Registre el resultado obtenido en la herramienta de cobertura.</p>
            <FieldLabel label="Resultado del análisis">
                <select className={inputClass} style={inputStyle} required value={sitio.resultadoCobertura}
                    onChange={e => onChange({ ...sitio, resultadoCobertura: e.target.value })}>
                    <option value="">Seleccione un resultado</option>
                    <option value="Favorable">Favorable</option>
                    <option value="Desfavorable">Desfavorable</option>
                </select>
            </FieldLabel>
            {sitio.resultadoCobertura === "Desfavorable" && <Notice tone="warning">
                El punto no tiene cobertura viable. Seleccione otra ubicación para continuar.
            </Notice>}
            {sitio.resultadoCobertura === "Favorable" && <FieldLabel label="Herramienta y referencia del informe">
                <input className={inputClass} style={inputStyle} required maxLength={300} value={sitio.referenciaAnalisis}
                    onChange={e => onChange({ ...sitio, referenciaAnalisis: e.target.value })} />
            </FieldLabel>}
        </div>}
        {sitio.historial !== null && <div className="grid gap-3 sm:grid-cols-2">
            <FieldLabel label="Nombre del sitio">
                <input className={inputClass} style={inputStyle} required maxLength={150} value={sitio.nombre}
                    onChange={e => onChange({ ...sitio, nombre: e.target.value })} />
            </FieldLabel>
            <FieldLabel label="Propiedad del terreno">
                <select className={inputClass} style={inputStyle} required value={sitio.propiedad}
                    onChange={e => onChange({ ...sitio, propiedad: e.target.value, referenciaPermiso: "" })}>
                    <option value="">Seleccione la propiedad</option>
                    <option value="radifax">Radifax</option>
                    <option value="tercero">Tercero</option>
                </select>
            </FieldLabel>
            {sitio.propiedad === "tercero" && <FieldLabel label="Referencia del permiso, si aplica">
                <input className={inputClass} style={inputStyle} maxLength={300} value={sitio.referenciaPermiso}
                    onChange={e => onChange({ ...sitio, referenciaPermiso: e.target.value })} />
            </FieldLabel>}
        </div>}
    </fieldset>;
}
