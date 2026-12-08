import { useState } from "react";
import { KeyRound } from "lucide-react";
import Modal from "./Modal";
import { Button, FieldLabel, Notice } from "./ui";
import { COLORS, inputClass, inputStyle } from "./uiTheme";
import { cambiarPasswordCuenta } from "../services/cuentasService";

// Requisitos de la política de seguridad (el servidor vuelve a validarlos).
const REQUISITOS = [
    ["Al menos 8 caracteres", (p) => p.length >= 8],
    ["Una letra mayúscula", (p) => /[A-ZÁÉÍÓÚÑ]/.test(p)],
    ["Una letra minúscula", (p) => /[a-záéíóúñ]/.test(p)],
    ["Un número", (p) => /\d/.test(p)],
    ["Un carácter especial (por ejemplo: !@#$%)", (p) => /[^\p{L}\d]/u.test(p)],
];

/**
 * Cambio de la contraseña de otra persona (administrador o gerencia).
 * Se cierran las sesiones de esa persona y queda registrado en la bitácora.
 */
export default function CambiarPasswordModal({ cuenta, open, onClose, onCambiada }) {
    const [password, setPassword] = useState("");
    const [confirmacion, setConfirmacion] = useState("");
    const [mostrar, setMostrar] = useState(false);
    const [guardando, setGuardando] = useState(false);
    const [error, setError] = useState("");

    function cerrar() {
        if (guardando) return;
        setPassword("");
        setConfirmacion("");
        setMostrar(false);
        setError("");
        onClose();
    }

    async function enviar(e) {
        e.preventDefault();
        if (guardando) return;

        if (password !== confirmacion) {
            setError("La confirmación no coincide con la nueva contraseña.");
            return;
        }

        setGuardando(true);
        setError("");

        try {
            const respuesta = await cambiarPasswordCuenta(cuenta.idUsuario, { nuevaPassword: password });
            setPassword("");
            setConfirmacion("");
            setMostrar(false);
            onCambiada?.(respuesta?.mensaje ?? "Contraseña cambiada correctamente.");
        } catch (err) {
            setError([err.message, ...(err.errores ?? [])].join(" "));
        } finally {
            setGuardando(false);
        }
    }

    const cumple = REQUISITOS.map(([, prueba]) => prueba(password));
    const todoCumple = cumple.every(Boolean) && password === confirmacion && confirmacion.length > 0;

    return (
        <Modal
            open={open}
            title="Cambiar contraseña"
            subtitle={cuenta ? `${cuenta.nombre} · ${cuenta.correo}` : undefined}
            icon={KeyRound}
            onClose={cerrar}
            width="max-w-lg"
        >
            {error && <Notice tone="error">{error}</Notice>}

            <form onSubmit={enviar}>
                <p className="text-sm mb-4" style={{ color: COLORS.muted }}>
                    Se cerrarán las sesiones abiertas de esta persona y deberá entrar con la contraseña nueva.
                    Comuníquesela por un medio seguro: el sistema no la envía por correo.
                </p>

                <div className="space-y-4">
                    <FieldLabel label="Contraseña nueva">
                        <input
                            type={mostrar ? "text" : "password"}
                            autoComplete="new-password"
                            className={inputClass}
                            style={inputStyle}
                            value={password}
                            required
                            maxLength={72}
                            disabled={guardando}
                            onChange={(e) => setPassword(e.target.value)}
                        />
                    </FieldLabel>

                    <FieldLabel label="Confirmar contraseña">
                        <input
                            type={mostrar ? "text" : "password"}
                            autoComplete="new-password"
                            className={inputClass}
                            style={inputStyle}
                            value={confirmacion}
                            required
                            maxLength={72}
                            disabled={guardando}
                            onChange={(e) => setConfirmacion(e.target.value)}
                        />
                    </FieldLabel>

                    <label className="flex items-center gap-2 text-sm" style={{ color: COLORS.charcoal }}>
                        <input type="checkbox" checked={mostrar} onChange={(e) => setMostrar(e.target.checked)} />
                        Mostrar contraseña
                    </label>
                </div>

                <ul className="mt-4 space-y-1 text-xs" aria-label="Requisitos de la contraseña">
                    {REQUISITOS.map(([texto], i) => (
                        <li key={texto} style={{ color: cumple[i] ? COLORS.greenDark ?? "#266A21" : COLORS.muted }}>
                            {cumple[i] ? "✓" : "•"} {texto}
                        </li>
                    ))}
                </ul>

                <div className="flex justify-end gap-3 mt-5">
                    <Button variant="ghost" onClick={cerrar} disabled={guardando}>Cancelar</Button>
                    <Button variant="primary" type="submit" disabled={guardando || !todoCumple}>
                        {guardando ? "Guardando..." : "Cambiar contraseña"}
                    </Button>
                </div>
            </form>
        </Modal>
    );
}
