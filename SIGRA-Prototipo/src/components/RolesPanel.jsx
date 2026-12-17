import { useEffect, useMemo, useState } from "react";
import {
    Building2, Check, FileText, Handshake, KeyRound, LayoutDashboard, Lock, Package, Plus, Radio, RadioTower,
    Route, Search, ShieldCheck, Sparkles, Users, Wrench,
} from "lucide-react";
import Modal from "./Modal";
import ConfirmModal from "./ConfirmModal";
import { Button, FieldLabel, Notice, Pill } from "./ui";
import { COLORS, inputClass, inputStyle } from "./uiTheme";
import * as api from "../services/rolesService";
import { ApiError } from "../services/apiClient";
import { esRolBase, quitarTildes } from "../utils/roles";
import { getRoleCeiling } from "../data/roleCapabilities";

const NOMBRE_ADMIN = "Administrador del sistema";
const ID_MODULO_USUARIOS = 1;

const ACCIONES = [
    { key: "lectura", label: "Lectura", corto: "Ver", ayuda: "Entrar al módulo y consultar" },
    { key: "escritura", label: "Escritura", corto: "Crear", ayuda: "Registrar información nueva" },
    { key: "edicion", label: "Edición", corto: "Editar", ayuda: "Modificar lo que ya existe" },
    { key: "eliminacion", label: "Eliminación", corto: "Eliminar", ayuda: "Desactivar, cancelar o eliminar" },
];

// Un ícono por módulo (el id coincide con la tabla Modulo de la base de datos).
const ICONOS_MODULO = {
    1: Users, 2: Wrench, 3: Radio, 4: Package, 5: LayoutDashboard, 6: Sparkles,
    7: FileText, 8: Route, 9: Handshake, 10: Building2, 11: RadioTower,
};

const FILTROS = [
    { key: "todos", label: "Todos" },
    { key: "base", label: "Roles base" },
    { key: "personalizados", label: "Creados por usted" },
    { key: "inactivos", label: "Inactivos" },
];

function permisosVacios(modulos) {
    return modulos.map((m) => ({
        idModulo: m.idModulo,
        lectura: false,
        escritura: false,
        edicion: false,
        eliminacion: false,
    }));
}

function combinarPermisos(modulos, actuales) {
    return permisosVacios(modulos).map((base) => {
        const existente = actuales.find((p) => p.idModulo === base.idModulo);
        return existente ? { ...base, ...existente } : base;
    });
}

const instantanea = (form) => JSON.stringify(form);

// Ver es la base de todo: sin Lectura no se puede entrar al módulo, así que las demás acciones la exigen.
function aplicarAccion(fila, accion, valor) {
    if (accion === "lectura") {
        return valor
            ? { ...fila, lectura: true }
            : { ...fila, lectura: false, escritura: false, edicion: false, eliminacion: false };
    }
    return valor ? { ...fila, [accion]: true, lectura: true } : { ...fila, [accion]: false };
}

// Un rol base no puede tener permisos que sus historias de usuario no le dan: se recortan al techo del rol.
function acotar(fila, nombreRol) {
    const techo = getRoleCeiling(nombreRol, fila.idModulo);
    return {
        ...fila,
        lectura: fila.lectura && techo.lectura,
        escritura: fila.escritura && techo.escritura,
        edicion: fila.edicion && techo.edicion,
        eliminacion: fila.eliminacion && techo.eliminacion,
    };
}

function nivelDe(fila) {
    if (!fila?.lectura) return { texto: "Sin acceso", tono: "neutral" };
    const extras = ["escritura", "edicion", "eliminacion"].filter((a) => fila[a]).length;
    if (extras === 0) return { texto: "Solo consulta", tono: "warning" };
    if (extras === 3) return { texto: "Acceso completo", tono: "positive" };
    return { texto: "Consulta y gestión parcial", tono: "positive" };
}

function Interruptor({ activo, deshabilitado, bloqueado, etiqueta, onCambio, corto }) {
    if (bloqueado) {
        return (
            <span
                role="img"
                aria-label={`${etiqueta}: no disponible para este rol`}
                className="inline-flex items-center justify-center gap-1 rounded-full text-xs px-3 py-1.5 min-w-[5.2rem] cursor-not-allowed select-none"
                style={{
                    color: "#A8A8A8",
                    border: `1px dashed ${COLORS.border}`,
                    backgroundImage: "repeating-linear-gradient(45deg, #F6F6F6, #F6F6F6 4px, #FFFFFF 4px, #FFFFFF 8px)",
                }}
            >
                <Lock size={11} aria-hidden="true" />
                {corto}
            </span>
        );
    }

    return (
        <button
            type="button"
            role="switch"
            aria-checked={activo}
            aria-label={etiqueta}
            disabled={deshabilitado}
            onClick={() => onCambio(!activo)}
            className="inline-flex items-center justify-center gap-1 rounded-full text-xs font-semibold px-3 py-1.5 min-w-[5.2rem] transition-colors disabled:opacity-50 disabled:cursor-not-allowed focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#2F7D28]"
            style={activo
                ? { backgroundColor: COLORS.green, color: COLORS.white, border: `1px solid ${COLORS.green}` }
                : { backgroundColor: COLORS.white, color: COLORS.muted, border: `1px solid ${COLORS.border}` }}
        >
            {activo && <Check size={13} aria-hidden="true" />}
            {corto}
        </button>
    );
}

function TarjetaRol({ rol, totalModulos, onAbrir }) {
    const base = esRolBase(rol.nombre);
    const porcentaje = totalModulos ? Math.round((rol.modulosConAcceso / totalModulos) * 100) : 0;
    const Icono = rol.nombre === NOMBRE_ADMIN ? ShieldCheck : base ? Users : KeyRound;

    return (
        <button
            type="button"
            onClick={() => onAbrir(rol)}
            className="text-left rounded-2xl bg-white p-5 transition-all hover:-translate-y-0.5 hover:shadow-md focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#2F7D28]"
            style={{ border: `1px solid ${COLORS.border}`, opacity: rol.activo ? 1 : 0.75 }}
        >
            <div className="flex items-start gap-3">
                <span
                    className="inline-flex h-11 w-11 shrink-0 items-center justify-center rounded-xl"
                    style={{ backgroundColor: COLORS.greenTint, color: COLORS.greenDark }}
                >
                    <Icono size={22} aria-hidden="true" />
                </span>
                <div className="min-w-0 flex-1">
                    <p className="text-base leading-tight" style={{ color: COLORS.charcoal, fontWeight: 600 }}>{rol.nombre}</p>
                    <div className="mt-1.5 flex flex-wrap gap-1.5">
                        <Pill tone={base ? "neutral" : "positive"}>{base ? "Rol base" : "Creado por usted"}</Pill>
                        {!rol.activo && <Pill tone="negative">Inactivo</Pill>}
                    </div>
                </div>
            </div>

            <p className="mt-3 text-sm line-clamp-2 min-h-[2.5rem]" style={{ color: COLORS.muted }}>
                {rol.descripcion || "Sin descripción"}
            </p>

            <div className="mt-4">
                <div className="flex items-center justify-between text-xs mb-1.5" style={{ color: COLORS.muted }}>
                    <span>Acceso a módulos</span>
                    <span style={{ color: COLORS.charcoal, fontWeight: 600 }}>{rol.modulosConAcceso} de {totalModulos}</span>
                </div>
                <div className="h-2 rounded-full overflow-hidden" style={{ backgroundColor: "#EDEDED" }} role="presentation">
                    <div className="h-full rounded-full" style={{ width: `${porcentaje}%`, backgroundColor: COLORS.green }} />
                </div>
            </div>

            <p className="mt-3 inline-flex items-center gap-1.5 text-xs" style={{ color: COLORS.muted }}>
                <Users size={14} aria-hidden="true" />
                {rol.usuarios ?? 0} {Number(rol.usuarios ?? 0) === 1 ? "cuenta" : "cuentas"}
            </p>
        </button>
    );
}

export default function RolesPanel({ user, onChanged }) {
    const [roles, setRoles] = useState([]);
    const [modulos, setModulos] = useState([]);
    const [cargando, setCargando] = useState(true);
    const [error, setError] = useState("");
    const [aviso, setAviso] = useState("");
    const [busqueda, setBusqueda] = useState("");
    const [filtro, setFiltro] = useState("todos");

    // Formulario único para crear y editar: { idRol|null, nombre, descripcion, activo, permisos }
    const [form, setForm] = useState(null);
    const [formInicial, setFormInicial] = useState("");
    const [cargandoForm, setCargandoForm] = useState(false);
    const [guardando, setGuardando] = useState(false);
    const [errorForm, setErrorForm] = useState("");
    const [confirmarDescartar, setConfirmarDescartar] = useState(false);

    const esAdministrador = user.role === NOMBRE_ADMIN;

    async function cargarRoles() {
        setCargando(true);
        setError("");

        try {
            const [data, modulosData] = await Promise.all([api.listarRoles(), api.listarModulos()]);

            setRoles(data.map((r) => ({ ...r, id: r.idRol })));
            setModulos(modulosData);
        } catch (e) {
            setError(e instanceof ApiError ? e.message : "No se pudieron cargar los roles.");
        } finally {
            setCargando(false);
        }
    }

    useEffect(() => {
        if (!esAdministrador) return;

        let activo = true;
        Promise.resolve().then(() => {
            if (activo) cargarRoles();
        });

        return () => {
            activo = false;
        };
    }, [esAdministrador]);

    const visibles = useMemo(() => {
        const texto = quitarTildes(busqueda);
        return roles
            .filter((r) => {
                if (filtro === "base") return esRolBase(r.nombre);
                if (filtro === "personalizados") return !esRolBase(r.nombre);
                if (filtro === "inactivos") return !r.activo;
                return true;
            })
            .filter((r) => !texto || quitarTildes(`${r.nombre} ${r.descripcion ?? ""}`).includes(texto));
    }, [roles, busqueda, filtro]);

    if (!esAdministrador) {
        return (
            <p className="text-sm" style={{ color: COLORS.muted }}>
                Solo el Administrador del sistema puede gestionar roles y permisos.
            </p>
        );
    }

    const esRolAdmin = form?.nombreOriginal === NOMBRE_ADMIN;
    const rolBase = !!form && (form.idRol === null ? false : esRolBase(form.nombreOriginal));
    const hayCambios = !!form && instantanea({ ...form, nombreOriginal: undefined }) !== formInicial;
    const totalCuentas = roles.reduce((n, r) => n + Number(r.usuarios ?? 0), 0);

    function abrirNuevo() {
        const nuevo = {
            idRol: null,
            nombreOriginal: "",
            nombre: "",
            descripcion: "",
            activo: true,
            permisos: permisosVacios(modulos),
        };

        setAviso("");
        setErrorForm("");
        setForm(nuevo);
        setFormInicial(instantanea({ ...nuevo, nombreOriginal: undefined }));
    }

    async function abrirEdicion(rol) {
        setAviso("");
        setErrorForm("");
        setCargandoForm(true);

        const base = {
            idRol: rol.idRol,
            nombreOriginal: rol.nombre,
            nombre: rol.nombre,
            descripcion: rol.descripcion || "",
            activo: rol.activo,
            permisos: permisosVacios(modulos),
        };

        setForm(base);
        setFormInicial("");

        try {
            const actuales = await api.obtenerPermisosRol(rol.idRol);
            const completo = { ...base, permisos: combinarPermisos(modulos, actuales).map((p) => acotar(p, rol.nombre)) };

            setForm(completo);
            setFormInicial(instantanea({ ...completo, nombreOriginal: undefined }));
        } catch (e) {
            setErrorForm(e instanceof ApiError ? e.message : "No se pudieron cargar los permisos del rol.");
        } finally {
            setCargandoForm(false);
        }
    }

    function cerrarForm(forzar = false) {
        if (guardando) return;

        if (!forzar && hayCambios) {
            setConfirmarDescartar(true);
            return;
        }

        setConfirmarDescartar(false);
        setForm(null);
        setErrorForm("");
    }

    function actualizarCampo(campo, valor) {
        setForm((f) => ({ ...f, [campo]: valor }));
    }

    function bloqueada(idModulo) {
        return esRolAdmin && idModulo === ID_MODULO_USUARIOS;
    }

    function cambiarPermisos(idModulo, transformar) {
        setForm((f) => ({
            ...f,
            permisos: f.permisos.map((p) => (p.idModulo === idModulo && !bloqueada(idModulo) ? acotar(transformar(p), f.nombreOriginal) : p)),
        }));
    }

    const actualizarCasilla = (idModulo, accion, valor) => cambiarPermisos(idModulo, (p) => aplicarAccion(p, accion, valor));

    function nivelFila(idModulo, nivel) {
        cambiarPermisos(idModulo, (p) => {
            if (nivel === "ninguno") return { ...p, lectura: false, escritura: false, edicion: false, eliminacion: false };
            if (nivel === "lectura") return { ...p, lectura: true, escritura: false, edicion: false, eliminacion: false };
            return { ...p, lectura: true, escritura: true, edicion: true, eliminacion: true };
        });
    }

    function marcarColumna(accion, valor) {
        setForm((f) => ({
            ...f,
            permisos: f.permisos.map((p) => {
                if (bloqueada(p.idModulo)) return p;
                if (valor && !getRoleCeiling(f.nombreOriginal, p.idModulo)[accion]) return p;
                return acotar(aplicarAccion(p, accion, valor), f.nombreOriginal);
            }),
        }));
    }

    function nivelTodos(nivel) {
        modulos.forEach((m) => nivelFila(m.idModulo, nivel));
    }

    async function guardar(e) {
        e.preventDefault();
        if (guardando || cargandoForm) return;

        const nombre = form.nombre.trim();
        if (!nombre) {
            setErrorForm("El nombre del rol es obligatorio.");
            return;
        }

        setGuardando(true);
        setErrorForm("");

        const datos = {
            nombre,
            descripcion: form.descripcion.trim(),
            activo: form.activo,
            permisos: form.permisos,
        };

        try {
            const guardado = form.idRol === null
                ? await api.crearRol(datos)
                : await api.guardarRol(form.idRol, datos);

            setForm(null);
            setAviso(form.idRol === null
                ? `El rol "${guardado.nombre}" se creó correctamente.`
                : `El rol "${guardado.nombre}" se guardó. Los cambios de permisos se aplican de inmediato y las personas conectadas los ven en menos de un minuto.`);
            await cargarRoles();
            onChanged?.();
        } catch (err) {
            const detalle = err instanceof ApiError ? [err.message, ...err.errores].join(" ") : "No se pudo guardar el rol.";
            setErrorForm(detalle);
        } finally {
            setGuardando(false);
        }
    }

    const permisosCompletos = form?.permisos ?? [];
    const modulosConAcceso = permisosCompletos.filter((p) => p.lectura).length;

    return (
        <div>
            <div className="flex flex-wrap items-start justify-between gap-4 mb-5">
                <div className="max-w-2xl">
                    <p className="text-sm" style={{ color: COLORS.muted }}>
                        Cada rol define a qué módulos entra y qué puede hacer en ellos. Los cambios se aplican de inmediato en la API
                        y a las personas conectadas les llegan en menos de un minuto, sin cerrar sesión.
                    </p>
                </div>
                <Button variant="primary" onClick={abrirNuevo} disabled={cargando || modulos.length === 0} className="inline-flex items-center gap-2">
                    <Plus size={16} aria-hidden="true" /> Nuevo rol
                </Button>
            </div>

            {error && <Notice tone="error">{error}</Notice>}
            {aviso && <Notice>{aviso}</Notice>}

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 mb-5">
                {[
                    { titulo: "Roles", valor: roles.length, detalle: `${roles.filter((r) => r.activo).length} activos` },
                    { titulo: "Cuentas con rol", valor: totalCuentas, detalle: "entre todos los roles" },
                    { titulo: "Módulos del sistema", valor: modulos.length, detalle: "se controlan desde aquí" },
                ].map((t) => (
                    <div key={t.titulo} className="rounded-2xl p-4" style={{ backgroundColor: COLORS.greenTint }}>
                        <p className="text-xs uppercase tracking-wide" style={{ color: COLORS.greenDark, fontWeight: 600 }}>{t.titulo}</p>
                        <p className="text-3xl leading-none mt-1.5" style={{ color: COLORS.greenDark, fontWeight: 700 }}>{cargando ? "–" : t.valor}</p>
                        <p className="text-xs mt-1.5" style={{ color: COLORS.muted }}>{t.detalle}</p>
                    </div>
                ))}
            </div>

            <div className="flex flex-wrap items-center gap-3 mb-4">
                <label className="relative flex-1 min-w-[14rem] max-w-sm">
                    <span className="sr-only">Buscar rol</span>
                    <Search size={16} className="absolute left-3.5 top-1/2 -translate-y-1/2" style={{ color: COLORS.muted }} aria-hidden="true" />
                    <input
                        type="search"
                        value={busqueda}
                        onChange={(e) => setBusqueda(e.target.value)}
                        placeholder="Buscar rol..."
                        className={`${inputClass} pl-10`}
                        style={inputStyle}
                    />
                </label>
                <div className="flex flex-wrap gap-2" role="group" aria-label="Filtrar roles">
                    {FILTROS.map((f) => (
                        <button
                            key={f.key}
                            type="button"
                            aria-pressed={filtro === f.key}
                            onClick={() => setFiltro(f.key)}
                            className="rounded-full px-3.5 py-1.5 text-xs font-semibold transition-colors"
                            style={filtro === f.key
                                ? { backgroundColor: COLORS.green, color: COLORS.white, border: `1px solid ${COLORS.green}` }
                                : { backgroundColor: COLORS.white, color: COLORS.muted, border: `1px solid ${COLORS.border}` }}
                        >
                            {f.label}
                        </button>
                    ))}
                </div>
            </div>

            {cargando ? (
                <p className="text-sm py-10 text-center" style={{ color: COLORS.muted }}>Cargando roles...</p>
            ) : visibles.length === 0 ? (
                <p className="text-sm py-10 text-center" style={{ color: COLORS.muted }}>
                    {roles.length === 0 ? "No hay roles registrados." : "Ningún rol coincide con la búsqueda."}
                </p>
            ) : (
                <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
                    {visibles.map((rol) => (
                        <TarjetaRol key={rol.idRol} rol={rol} totalModulos={modulos.length} onAbrir={abrirEdicion} />
                    ))}
                </div>
            )}

            <Modal
                open={!!form}
                title={form?.idRol === null ? "Nuevo rol" : form?.nombreOriginal}
                subtitle={form?.idRol === null
                    ? "Defina el nombre, el estado y los permisos. Todo se guarda con un solo botón."
                    : "Edite los datos y permisos del rol y guarde todo con un solo botón."}
                icon={ShieldCheck}
                onClose={() => cerrarForm()}
                width="max-w-4xl"
                footer={form && (
                    <>
                        <Button variant="ghost" onClick={() => cerrarForm()} disabled={guardando}>
                            Cancelar
                        </Button>
                        <Button
                            variant="primary"
                            type="submit"
                            form="rol-form"
                            disabled={guardando || cargandoForm || (form.idRol !== null && !hayCambios)}
                        >
                            {guardando ? "Guardando..." : "Guardar"}
                        </Button>
                    </>
                )}
            >
                {form && (
                    <form onSubmit={guardar} id="rol-form">
                        {errorForm && <Notice tone="error">{errorForm}</Notice>}

                        <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 mb-4">
                            <FieldLabel label="Nombre del rol *">
                                <input
                                    className={inputClass}
                                    style={inputStyle}
                                    value={form.nombre}
                                    onChange={(e) => actualizarCampo("nombre", e.target.value)}
                                    maxLength={100}
                                    required
                                    disabled={esRolAdmin || guardando}
                                />
                            </FieldLabel>

                            <FieldLabel label="Descripción">
                                <textarea
                                    className={inputClass}
                                    style={inputStyle}
                                    value={form.descripcion}
                                    onChange={(e) => actualizarCampo("descripcion", e.target.value)}
                                    maxLength={250}
                                    rows={2}
                                    disabled={guardando}
                                />
                            </FieldLabel>
                        </div>

                        <label
                            className="flex items-start gap-3 rounded-xl p-4 mb-4 cursor-pointer"
                            style={{
                                border: `1px solid ${COLORS.border}`,
                                backgroundColor: form.activo ? COLORS.greenTint : "#FAFAFA",
                                opacity: esRolAdmin ? 0.7 : 1,
                            }}
                        >
                            <input
                                type="checkbox"
                                className="mt-0.5"
                                checked={form.activo}
                                onChange={(e) => actualizarCampo("activo", e.target.checked)}
                                disabled={esRolAdmin || guardando}
                                style={{ accentColor: COLORS.green }}
                            />
                            <span>
                                <span className="block text-sm" style={{ color: COLORS.charcoal, fontWeight: 600 }}>
                                    Rol activo
                                </span>
                                <span className="block text-xs mt-0.5" style={{ color: COLORS.muted }}>
                                    {esRolAdmin
                                        ? "El rol Administrador del sistema no se puede desactivar ni renombrar."
                                        : "Un rol inactivo no se puede asignar a nuevas cuentas; las cuentas que ya lo tienen lo conservan."}
                                </span>
                            </span>
                        </label>

                        {esRolAdmin ? (
                            <Notice>
                                El Administrador del sistema tiene siempre acceso completo a todos los módulos. Sus permisos no se pueden
                                quitar; aquí solo puede cambiar la descripción del rol.
                            </Notice>
                        ) : rolBase ? (
                            <Notice>
                                Rol base de Radifax. Los permisos que no corresponden a sus funciones aparecen con un candado y no se pueden
                                activar (por ejemplo, el Técnico no crea giras). Los demás puede marcarlos o quitarlos; los cambios se aplican
                                al presionar Guardar.
                            </Notice>
                        ) : (
                            <Notice>
                                Este rol se rige únicamente por esta matriz. Para operar en Tickets de servicio técnico hace falta un rol
                                base: allí un rol nuevo solo consulta.
                            </Notice>
                        )}

                        <div className="flex flex-wrap items-center justify-between gap-3 mt-5 mb-3">
                            <div>
                                <h3 className="text-xs uppercase tracking-wide" style={{ color: COLORS.muted, fontWeight: 600 }}>
                                    Permisos por módulo
                                </h3>
                                <p className="text-sm mt-0.5" style={{ color: COLORS.charcoal }}>
                                    Verá <strong>{modulosConAcceso}</strong> de {modulos.length} módulos
                                </p>
                            </div>
                            <div className="flex flex-wrap items-center gap-2" role="group" aria-label="Aplicar a todos los módulos">
                                <span className="text-xs" style={{ color: COLORS.muted }}>Aplicar a todos:</span>
                                <Button className="!px-3 !py-1.5 !text-xs" disabled={guardando || cargandoForm} onClick={() => nivelTodos("ninguno")}>Sin acceso</Button>
                                <Button className="!px-3 !py-1.5 !text-xs" disabled={guardando || cargandoForm} onClick={() => nivelTodos("lectura")}>Solo consulta</Button>
                                <Button className="!px-3 !py-1.5 !text-xs" disabled={guardando || cargandoForm} onClick={() => nivelTodos("completo")}>Acceso completo</Button>
                            </div>
                        </div>

                        {cargandoForm ? (
                            <p className="text-sm" style={{ color: COLORS.muted }}>Cargando permisos...</p>
                        ) : (
                            <div className="rounded-2xl overflow-hidden" style={{ border: `1px solid ${COLORS.border}` }}>
                                <div
                                    className="hidden md:grid items-center gap-2 px-4 py-2.5 text-xs uppercase tracking-wide"
                                    style={{ gridTemplateColumns: "minmax(0,1fr) repeat(4, 5.6rem)", backgroundColor: COLORS.greenTint, color: COLORS.muted }}
                                >
                                    <span>Módulo</span>
                                    {ACCIONES.map((a) => {
                                        const aplicables = permisosCompletos.filter((p) => getRoleCeiling(form.nombreOriginal, p.idModulo)[a.key]);
                                        const todos = aplicables.length > 0 && aplicables.every((p) => p[a.key]);
                                        return (
                                            <label key={a.key} className="flex flex-col items-center gap-1 cursor-pointer text-center" title={`${a.ayuda}. Marcar o quitar en todos los módulos.`}>
                                                {a.corto}
                                                <input
                                                    type="checkbox"
                                                    checked={todos}
                                                    disabled={aplicables.length === 0}
                                                    onChange={(e) => marcarColumna(a.key, e.target.checked)}
                                                    aria-label={`Marcar todos: ${a.label}`}
                                                    style={{ accentColor: COLORS.green }}
                                                />
                                            </label>
                                        );
                                    })}
                                </div>

                                <ul>
                                    {modulos.map((modulo) => {
                                        const fila = permisosCompletos.find((p) => p.idModulo === modulo.idModulo);
                                        const Icono = ICONOS_MODULO[modulo.idModulo] ?? ShieldCheck;
                                        const nivel = nivelDe(fila);
                                        const fijo = bloqueada(modulo.idModulo);
                                        const techo = getRoleCeiling(form.nombreOriginal, modulo.idModulo);
                                        const noAplica = !techo.lectura;

                                        return (
                                            <li
                                                key={modulo.idModulo}
                                                className="grid items-center gap-x-2 gap-y-2 px-4 py-3 grid-cols-2 md:[grid-template-columns:minmax(0,1fr)_repeat(4,5.6rem)]"
                                                style={{ borderTop: `1px solid ${COLORS.border}`, backgroundColor: fila?.lectura ? "#FBFDFB" : COLORS.white }}
                                            >
                                                <div className="col-span-2 md:col-span-1 flex items-center gap-3 min-w-0">
                                                    <span
                                                        className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-lg"
                                                        style={fila?.lectura
                                                            ? { backgroundColor: COLORS.greenTint, color: COLORS.greenDark }
                                                            : { backgroundColor: "#F1F1F1", color: COLORS.muted }}
                                                    >
                                                        <Icono size={18} aria-hidden="true" />
                                                    </span>
                                                    <div className="min-w-0">
                                                        <p className="text-sm leading-tight" style={{ color: COLORS.charcoal, fontWeight: 600 }}>{modulo.nombre}</p>
                                                        <div className="mt-1 flex flex-wrap items-center gap-1.5">
                                                            {noAplica ? (
                                                                <span className="inline-flex items-center gap-1 text-xs" style={{ color: COLORS.muted }}>
                                                                    <Lock size={12} aria-hidden="true" /> No aplica a este rol
                                                                </span>
                                                            ) : (
                                                                <Pill tone={nivel.tono}>{nivel.texto}</Pill>
                                                            )}
                                                            {fijo && (
                                                                <span className="inline-flex items-center gap-1 text-xs" style={{ color: COLORS.muted }}>
                                                                    <Lock size={12} aria-hidden="true" /> Siempre con acceso total
                                                                </span>
                                                            )}
                                                        </div>
                                                        {modulo.idModulo === 6 && (
                                                            <p className="mt-1 text-xs" style={{ color: COLORS.muted }}>
                                                                Configuración del agente. El asistente de IA (botón verde de la esquina) lo pueden usar todos los roles.
                                                            </p>
                                                        )}
                                                    </div>
                                                </div>

                                                {ACCIONES.map((a) => (
                                                    <div
                                                        key={a.key}
                                                        className="flex justify-center"
                                                        title={techo[a.key] ? a.ayuda : `El rol ${form.nombreOriginal} no puede hacer esto según sus historias de usuario.`}
                                                    >
                                                        <Interruptor
                                                            activo={!!fila?.[a.key]}
                                                            bloqueado={!techo[a.key] && !fijo}
                                                            deshabilitado={fijo || guardando}
                                                            etiqueta={`${a.label}: ${modulo.nombre}`}
                                                            corto={a.corto}
                                                            onCambio={(valor) => actualizarCasilla(modulo.idModulo, a.key, valor)}
                                                        />
                                                    </div>
                                                ))}
                                            </li>
                                        );
                                    })}
                                </ul>
                            </div>
                        )}

                        <p className="text-xs mt-3" style={{ color: COLORS.muted }}>
                            <strong>Ver</strong> es la base: sin ella no se entra al módulo, por eso Crear, Editar y Eliminar la activan solos.
                        </p>
                    </form>
                )}
            </Modal>

            <ConfirmModal
                open={confirmarDescartar}
                title="¿Descartar los cambios?"
                message="Hay cambios sin guardar en este rol. Si cierra ahora se perderán."
                confirmLabel="Descartar cambios"
                cancelLabel="Seguir editando"
                tone="danger"
                onConfirm={() => cerrarForm(true)}
                onCancel={() => setConfirmarDescartar(false)}
            />
        </div>
    );
}
