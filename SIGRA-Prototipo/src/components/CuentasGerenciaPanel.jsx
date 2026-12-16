import { useEffect, useState } from "react";
import { KeyRound, RefreshCw } from "lucide-react";
import DataTable from "./DataTable";
import CambiarPasswordModal from "./CambiarPasswordModal";
import { Button, FieldLabel, Notice, Pill } from "./ui";
import { COLORS, inputClass, inputStyle } from "./uiTheme";
import { listarDirectorio } from "../services/cuentasService";
import { formatearFechaHora } from "../utils/format";

/**
 * Vista de la gerencia en "Usuarios y accesos": directorio de cuentas (sin datos personales ni salario)
 * y la función de cambiar la contraseña. Crear, editar y cambiar roles sigue siendo del administrador.
 */
export default function CuentasGerenciaPanel() {
    const [texto, setTexto] = useState("");
    const [textoAplicado, setTextoAplicado] = useState("");
    const [pagina, setPagina] = useState(1);
    const [tamano, setTamano] = useState(12);
    const [datos, setDatos] = useState({ items: [], total: 0 });
    const [cargando, setCargando] = useState(true);
    const [error, setError] = useState("");
    const [aviso, setAviso] = useState("");
    const [seleccionada, setSeleccionada] = useState(null);
    const [version, setVersion] = useState(0);

    useEffect(() => {
        const espera = setTimeout(() => {
            setTextoAplicado(texto.trim());
            setPagina(1);
        }, 350);
        return () => clearTimeout(espera);
    }, [texto]);

    useEffect(() => {
        let vigente = true;

        Promise.resolve()
            .then(() => {
                if (!vigente) return null;
                setCargando(true);
                setError("");
                return listarDirectorio({ texto: textoAplicado, pagina, tamanoPagina: tamano });
            })
            .then((r) => { if (vigente && r) setDatos(r); })
            .catch((e) => { if (vigente) setError(e.message); })
            .finally(() => { if (vigente) setCargando(false); });

        return () => { vigente = false; };
    }, [textoAplicado, pagina, tamano, version]);

    const filas = datos.items.map((c) => ({
        ...c,
        id: c.idUsuario,
        ultimoAccesoTexto: formatearFechaHora(c.ultimoAcceso, "Sin registro"),
    }));

    const columnas = [
        { key: "nombre", label: "Nombre", render: (c) => <span style={{ fontWeight: 600 }}>{c.nombre}</span> },
        { key: "correo", label: "Correo" },
        { key: "rol", label: "Rol" },
        {
            key: "estado",
            label: "Estado",
            render: (c) => (
                <Pill tone={!c.activo ? "negative" : c.bloqueada ? "warning" : "positive"}>
                    {!c.activo ? "Inactivo" : c.bloqueada ? "Bloqueada" : "Activo"}
                </Pill>
            ),
        },
        { key: "ultimoAccesoTexto", label: "Último acceso" },
        {
            key: "acciones",
            label: "Acciones",
            render: (c) => (
                <Button
                    onClick={(e) => { e.stopPropagation(); setAviso(""); setSeleccionada(c); }}
                    aria-label={`Cambiar la contraseña de ${c.nombre}`}
                >
                    <span className="inline-flex items-center gap-1.5"><KeyRound size={14} /> Cambiar contraseña</span>
                </Button>
            ),
        },
    ];

    return (
        <div>
            <p className="text-sm mb-4" style={{ color: COLORS.muted }}>
                Desde aquí puede cambiar la contraseña de las cuentas del personal. Las cuentas de administración
                solo las puede cambiar un administrador del sistema.
            </p>

            {aviso && <Notice>{aviso}</Notice>}
            {error && <Notice tone="error">{error}</Notice>}

            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4 mb-4">
                <FieldLabel label="Buscar">
                    <input
                        type="search"
                        className={inputClass}
                        style={inputStyle}
                        placeholder="Nombre o correo"
                        value={texto}
                        maxLength={150}
                        onChange={(e) => setTexto(e.target.value)}
                    />
                </FieldLabel>
            </div>

            <div className="flex flex-wrap gap-2 mb-5">
                <Button onClick={() => setVersion((v) => v + 1)} disabled={cargando}>
                    <span className="inline-flex items-center gap-2">
                        <RefreshCw size={14} className={cargando ? "animate-spin" : ""} />
                        Actualizar lista
                    </span>
                </Button>
            </div>

            <DataTable
                layout="table"
                columns={columnas}
                rows={filas}
                loading={cargando}
                serverPagination={{
                    page: pagina,
                    pageSize: tamano,
                    total: datos.total,
                    onPageChange: setPagina,
                    onPageSizeChange: (n) => { setTamano(n); setPagina(1); },
                }}
                emptyMessage="No hay cuentas que coincidan con la búsqueda."
            />

            {seleccionada && (
                <CambiarPasswordModal
                    cuenta={seleccionada}
                    open
                    onClose={() => setSeleccionada(null)}
                    onCambiada={(mensaje) => {
                        setSeleccionada(null);
                        setAviso(mensaje);
                        setVersion((v) => v + 1);
                    }}
                />
            )}
        </div>
    );
}
