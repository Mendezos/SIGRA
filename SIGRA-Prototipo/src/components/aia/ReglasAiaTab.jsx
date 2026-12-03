import { useCallback, useEffect, useState } from "react";
import { FlaskConical, History, Play, Plug, Settings2 } from "lucide-react";
import Modal from "../Modal";
import { Button, FieldLabel, Notice, Pill } from "../ui";
import { COLORS, inputClass, inputStyle } from "../uiTheme";
import { ApiError } from "../../services/apiClient";
import * as api from "../../services/aiaService";
import { PARAMETROS, fechaHoraAia, guion, nombreParametro } from "./helpers";

function leerParametros(json) {
    try {
        const obj = JSON.parse(json || "{}");
        return obj && typeof obj === "object" ? obj : {};
    } catch {
        return {};
    }
}

function ResultadoPrueba({ r }) {
    return (
        <div className="rounded-lg px-3 py-3 text-sm space-y-2" style={{ backgroundColor: "#F6FAF5", border: `1px solid ${COLORS.border}` }}>
            <p style={{ color: COLORS.charcoal }}>
                <span style={{ fontWeight: 700 }}>{r.detectados}</span> de <span style={{ fontWeight: 700 }}>{r.evaluados}</span> evaluados cumplirían la regla con estos valores.
            </p>
            {r.descripcion && <p className="text-xs" style={{ color: COLORS.muted }}>{r.descripcion}</p>}
            {r.muestra?.length > 0 && (
                <table className="w-full text-xs">
                    <thead><tr className="text-left" style={{ color: COLORS.muted }}><th className="py-1 pr-2 font-medium">Elemento</th><th className="py-1 pr-2 font-medium">Con estos valores</th><th className="py-1 font-medium">Con los valores actuales</th></tr></thead>
                    <tbody>
                        {r.muestra.map((m) => (
                            <tr key={m.elemento} className="border-t" style={{ borderColor: COLORS.border }}>
                                <td className="py-1 pr-2">{m.elemento}</td><td className="py-1 pr-2">{m.valor}</td><td className="py-1">{guion(m.valorActual)}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            )}
            <p className="text-[11px]" style={{ color: COLORS.muted }}>Es solo una simulación: no se guardó ni se avisó a nadie.</p>
        </div>
    );
}

function ModalEditar({ regla, onClose, onGuardada }) {
    const original = leerParametros(regla.parametrosJson);
    const [valores, setValores] = useState(() => Object.fromEntries(Object.entries(original).map(([k, v]) => [k, String(v)])));
    const [activa, setActiva] = useState(regla.activa);
    const [responsable, setResponsable] = useState(regla.responsableEscalamiento ?? "");
    const [usuarios, setUsuarios] = useState(null);
    const [observacion, setObservacion] = useState("");
    const [prueba, setPrueba] = useState(null);
    const [error, setError] = useState("");
    const [trabajando, setTrabajando] = useState(false);

    useEffect(() => {
        let activo = true;
        api.listarUsuariosResponsablesAia()
            .then((lista) => { if (activo) setUsuarios(lista); })
            .catch(() => { if (activo) setUsuarios([]); });
        return () => { activo = false; };
    }, []);

    // Si el valor guardado no coincide con ningún usuario (por ejemplo un cargo escrito antes), se conserva como opción para no perderlo.
    const opcionesResponsable = usuarios ?? [];
    const valorActualExtra = responsable && !opcionesResponsable.some((u) => u.nombre === responsable);

    function parametros() {
        const salida = { ...original };
        for (const clave of Object.keys(original)) {
            const texto = String(valores[clave] ?? "").trim();
            if (texto === "" || Number.isNaN(Number(texto))) throw new Error(`Escriba un número en "${nombreParametro(clave)}".`);
            salida[clave] = Number(texto);
        }
        return salida;
    }

    async function probar() {
        setTrabajando(true);
        try {
            setPrueba(await api.probarReglaAia(regla.codigo, parametros()));
            setError("");
        } catch (e) {
            setPrueba(null);
            setError(e instanceof ApiError || e instanceof Error ? e.message : "No se pudo probar la regla.");
        } finally {
            setTrabajando(false);
        }
    }

    async function guardar(e) {
        e.preventDefault();
        setTrabajando(true);
        try {
            await api.guardarReglaAia(regla.codigo, {
                parametrosJson: JSON.stringify(parametros()),
                activa,
                responsableEscalamiento: responsable.trim() || null,
                observacion: observacion.trim() || null,
            });
            onGuardada(`La regla «${regla.nombre}» se guardó como una versión nueva.`);
        } catch (err) {
            setError(err instanceof ApiError || err instanceof Error ? err.message : "No se pudo guardar la regla.");
            setTrabajando(false);
        }
    }

    return (
        <Modal open onClose={onClose} icon={Settings2} title="Editar regla" subtitle={regla.nombre} width="max-w-xl"
            footer={<div className="flex justify-end gap-2"><Button onClick={onClose}>Cancelar</Button><Button onClick={probar} disabled={trabajando}><FlaskConical size={14} className="inline mr-1.5" />Probar</Button><Button variant="primary" type="submit" form="form-regla-aia" disabled={trabajando}>{trabajando ? "Procesando..." : "Guardar cambios"}</Button></div>}>
            <form id="form-regla-aia" onSubmit={guardar} noValidate className="space-y-4">
                <p className="text-sm" style={{ color: COLORS.muted }}>{regla.descripcion}</p>
                <label className="flex items-center gap-2 text-sm cursor-pointer" style={{ color: COLORS.charcoal }}>
                    <input type="checkbox" checked={activa} onChange={(e) => setActiva(e.target.checked)} />
                    Regla activa {!activa && <span style={{ color: COLORS.muted }}>(si se desactiva, el agente deja de aplicarla)</span>}
                </label>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                    {Object.keys(original).map((clave) => (
                        <FieldLabel key={clave} label={nombreParametro(clave)}>
                            <input type="number" step="any" value={valores[clave] ?? ""} onChange={(e) => { setValores({ ...valores, [clave]: e.target.value }); setPrueba(null); setError(""); }} className={inputClass} style={inputStyle} />
                            {PARAMETROS[clave]?.ayuda && <span className="block text-[11px] mt-1" style={{ color: COLORS.muted }}>{PARAMETROS[clave].ayuda}</span>}
                        </FieldLabel>
                    ))}
                </div>
                <FieldLabel label="Responsable de escalamiento">
                    <select value={responsable} onChange={(e) => setResponsable(e.target.value)} disabled={usuarios === null} className={inputClass} style={inputStyle}>
                        {usuarios === null && <option value={responsable}>{responsable || "Cargando usuarios..."}</option>}
                        {valorActualExtra && usuarios !== null && <option value={responsable}>{responsable} (valor actual)</option>}
                        {usuarios !== null && !responsable && <option value="">Seleccione un usuario</option>}
                        {opcionesResponsable.map((u) => <option key={u.idUsuario} value={u.nombre}>{u.nombre}{u.rol ? ` · ${u.rol}` : ""}</option>)}
                    </select>
                </FieldLabel>
                <FieldLabel label="Motivo del cambio (opcional)">
                    <input type="text" value={observacion} onChange={(e) => setObservacion(e.target.value)} maxLength={300} className={inputClass} style={inputStyle} placeholder="Queda en el historial de versiones" />
                </FieldLabel>
                {error && <p role="alert" className="text-sm" style={{ color: COLORS.red }}>{error}</p>}
                {prueba && <ResultadoPrueba r={prueba} />}
            </form>
        </Modal>
    );
}

function ModalVersiones({ regla, onClose }) {
    const [versiones, setVersiones] = useState(null);
    const [error, setError] = useState("");

    useEffect(() => {
        let activo = true;
        api.historialReglaAia(regla.codigo)
            .then((v) => activo && setVersiones(v))
            .catch((e) => activo && setError(e instanceof ApiError ? e.message : "No se pudo cargar el historial de la regla."));
        return () => {
            activo = false;
        };
    }, [regla.codigo]);

    return (
        <Modal open onClose={onClose} icon={History} title="Historial de versiones" subtitle={regla.nombre} width="max-w-2xl"
            footer={<div className="flex justify-end"><Button variant="primary" onClick={onClose}>Cerrar</Button></div>}>
            {error && <Notice tone="error">{error}</Notice>}
            {!versiones && !error && <p className="text-sm" style={{ color: COLORS.muted }}>Cargando...</p>}
            {versiones && (
                <ul className="space-y-2">
                    {versiones.map((v) => (
                        <li key={v.idVersion} className="rounded-lg border px-3 py-2 text-sm" style={{ borderColor: COLORS.border }}>
                            <span style={{ fontWeight: 600 }}>Versión {v.version}</span>
                            <span style={{ color: COLORS.muted }}> · {fechaHoraAia(v.fecha)} · {guion(v.usuario)} · {v.activa ? "Activa" : "Inactiva"}</span>
                            <p className="text-xs mt-1" style={{ color: COLORS.charcoal }}>
                                {Object.entries(leerParametros(v.parametrosJson)).map(([k, val]) => `${nombreParametro(k)}: ${val}`).join(" · ") || "Sin parámetros"}
                            </p>
                            {v.observacion && <p className="text-xs mt-0.5" style={{ color: COLORS.muted }}>{v.observacion}</p>}
                        </li>
                    ))}
                </ul>
            )}
        </Modal>
    );
}

// AIA-008: el administrador ajusta qué detecta el agente y desde cuándo avisa, y ve cada cambio con su versión.
export default function ReglasAiaTab({ onChanged }) {
    const [reglas, setReglas] = useState(null);
    const [editando, setEditando] = useState(null);
    const [versiones, setVersiones] = useState(null);
    const [error, setError] = useState("");
    const [mensaje, setMensaje] = useState("");
    const [ejecutando, setEjecutando] = useState(false);
    const [probando, setProbando] = useState(false);
    const [conexion, setConexion] = useState(null);

    const cargar = useCallback(async () => {
        try {
            setReglas(await api.listarReglasAia());
            setError("");
        } catch (e) {
            setReglas(null);
            setError(e instanceof ApiError ? e.message : "No se pudieron cargar las reglas del agente.");
        }
    }, []);

    useEffect(() => {
        let activo = true;
        Promise.resolve().then(() => activo && cargar());
        return () => {
            activo = false;
        };
    }, [cargar]);

    async function ejecutar() {
        setEjecutando(true);
        setMensaje("");
        try {
            const r = await api.ejecutarDeteccionesAia();
            const f = r.fallas?.nuevos ?? 0;
            const c = r.clientes?.nuevos ?? 0;
            if (r.errores?.length) setError(r.errores.join(" "));
            else setError("");
            setMensaje(`Revisión terminada: ${f} aviso(s) nuevo(s) de fallas repetidas y ${c} de clientes con muchos reportes.`);
            onChanged?.();
        } catch (e) {
            setError(e instanceof ApiError ? e.message : "No se pudo ejecutar la revisión.");
        } finally {
            setEjecutando(false);
        }
    }

    async function probarConexion() {
        setProbando(true);
        setConexion(null);
        try {
            setConexion(await api.probarModeloAia());
        } catch (e) {
            setConexion({ disponible: false, mensaje: e instanceof ApiError ? e.message : "No se pudo probar la conexión con Claude." });
        } finally {
            setProbando(false);
        }
    }

    return (
        <div>
            <div className="flex flex-wrap items-start justify-between gap-3 mb-4">
                <p className="text-sm flex-1 min-w-[16rem]" style={{ color: COLORS.muted }}>
                    Reglas con las que el agente detecta casos, avisa y calcula la prioridad. Los valores iniciales son provisionales: cada cambio crea una versión nueva y queda en el historial.
                </p>
                <div className="flex flex-wrap gap-2">
                    <Button onClick={probarConexion} disabled={probando}><Plug size={14} className="inline mr-1.5" />{probando ? "Probando..." : "Probar conexión con Claude"}</Button>
                    <Button onClick={ejecutar} disabled={ejecutando}><Play size={14} className="inline mr-1.5" />{ejecutando ? "Revisando..." : "Ejecutar revisión ahora"}</Button>
                </div>
            </div>

            {conexion && (
                <Notice tone={conexion.disponible ? "success" : "error"}>
                    {conexion.disponible
                        ? `Claude responde bien. Modelo ${conexion.modelo}, ${conexion.milisegundos} ms, ${conexion.tokensEntrada + conexion.tokensSalida} tokens usados en la prueba.`
                        : conexion.mensaje}
                </Notice>
            )}

            {error && <Notice tone="error">{error}</Notice>}
            {mensaje && <Notice tone="success">{mensaje}</Notice>}
            {!reglas && !error && <p className="text-sm py-6 text-center" style={{ color: COLORS.muted }}>Cargando reglas...</p>}

            {reglas && (
                <ul className="space-y-3">
                    {reglas.map((r) => (
                        <li key={r.codigo} className="rounded-xl px-4 py-3 bg-white" style={{ border: `1px solid ${COLORS.border}` }}>
                            <div className="flex flex-wrap items-start gap-3">
                                <div className="flex-1 min-w-[16rem]">
                                    <p className="text-sm" style={{ color: COLORS.charcoal, fontWeight: 600 }}>{r.nombre}</p>
                                    <p className="text-xs mt-0.5" style={{ color: COLORS.muted }}>{r.descripcion}</p>
                                    <p className="text-xs mt-2" style={{ color: COLORS.charcoal }}><span style={{ fontWeight: 600 }}>Cuándo: </span>{r.condicion}</p>
                                    <p className="text-xs mt-0.5" style={{ color: COLORS.charcoal }}><span style={{ fontWeight: 600 }}>Qué hace: </span>{r.accion}</p>
                                    <p className="text-xs mt-0.5" style={{ color: COLORS.charcoal }}><span style={{ fontWeight: 600 }}>Escala a: </span>{r.responsableEscalamiento}</p>
                                    <p className="text-xs mt-1" style={{ color: COLORS.muted }}>
                                        {Object.entries(leerParametros(r.parametrosJson)).map(([k, v]) => `${nombreParametro(k)}: ${v}`).join(" · ")}
                                    </p>
                                    <p className="text-[11px] mt-1" style={{ color: COLORS.muted }}>
                                        {r.idHistoria} · Versión {r.version} · Modificada {fechaHoraAia(r.fechaModificacion)}{r.usuarioModifico ? ` por ${r.usuarioModifico}` : ""}
                                    </p>
                                </div>
                                <Pill tone={r.activa ? "positive" : "neutral"}>{r.activa ? "Activa" : "Inactiva"}</Pill>
                            </div>
                            <div className="flex gap-2 mt-3">
                                <Button variant="primary" onClick={() => { setEditando(r); setMensaje(""); }}>Editar</Button>
                                <Button onClick={() => setVersiones(r)}>Historial de versiones</Button>
                            </div>
                        </li>
                    ))}
                </ul>
            )}

            {editando && <ModalEditar key={editando.codigo + editando.version} regla={editando} onClose={() => setEditando(null)} onGuardada={(t) => { setEditando(null); setMensaje(t); cargar(); onChanged?.(); }} />}
            {versiones && <ModalVersiones regla={versiones} onClose={() => setVersiones(null)} />}
        </div>
    );
}
