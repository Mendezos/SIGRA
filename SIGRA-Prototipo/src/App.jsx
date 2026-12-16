import { useEffect, useRef, useState } from "react";
import Auth from "./pages/Auth";
import Dashboard from "./pages/Dashboard";
import AvisoServidorLento from "./components/AvisoServidorLento";
import RestablecerPassword from "./pages/RestablecerPassword";
import ResponderEncuesta from "./pages/ResponderEncuesta";
import { obtenerPerfil, logout as logoutApi } from "./services/authService";
import { getToken, clearToken, setOnSesionInvalida, TOKEN_KEY } from "./services/apiClient";
import { buildUser } from "./utils/user";

const ES_RESTABLECER_PASSWORD = window.location.pathname === "/restablecer-password";
const ES_RESPONDER_ENCUESTA = window.location.pathname.startsWith("/encuestas/responder/");
const HAY_TOKEN_INICIAL = !ES_RESTABLECER_PASSWORD && !!getToken();
const CLAVE_AVISO = "sigra_aviso_sesion";

// Si el aviso quedó guardado antes de recargar, se muestra una vez y se borra.
function leerAviso() {
    try {
        const aviso = sessionStorage.getItem(CLAVE_AVISO);
        if (aviso) sessionStorage.removeItem(CLAVE_AVISO);
        return aviso ?? "";
    } catch {
        return "";
    }
}

export default function App() {
    const [user, setUser] = useState(null);
    const [cargando, setCargando] = useState(HAY_TOKEN_INICIAL);
    const [sesionExpirada, setSesionExpirada] = useState(false);
    const cierreVoluntario = useRef(false);
    const [avisoPestanas, setAvisoPestanas] = useState(leerAviso);

    // La sesión se guarda en el navegador y es compartida por todas las pestañas. Si otra pestaña inicia, cierra o cambia
    // la sesión, esta se recarga para mostrar la misma cuenta; así ninguna pestaña actúa con una cuenta distinta a la que muestra.
    useEffect(() => {
        if (ES_RESTABLECER_PASSWORD) return undefined;

        function alCambiarAlmacenamiento(evento) {
            if (evento.key !== null && evento.key !== TOKEN_KEY) return;
            try {
                sessionStorage.setItem(CLAVE_AVISO, "La sesión cambió en otra pestaña. Esta pestaña ahora usa la misma sesión.");
            } catch {
                // sin sessionStorage: se recarga igual, solo sin aviso
            }
            window.location.reload();
        }

        window.addEventListener("storage", alCambiarAlmacenamiento);
        return () => window.removeEventListener("storage", alCambiarAlmacenamiento);
    }, []);

    useEffect(() => {
        if (!avisoPestanas) return undefined;
        const temporizador = setTimeout(() => setAvisoPestanas(""), 7000);
        return () => clearTimeout(temporizador);
    }, [avisoPestanas]);

    useEffect(() => {
        setOnSesionInvalida(() => {
            setUser(null);
            if (!cierreVoluntario.current) setSesionExpirada(true);
        });
    }, []);

    useEffect(() => {
        if (!HAY_TOKEN_INICIAL) return;

        obtenerPerfil()
            .then((perfil) => setUser(buildUser(perfil)))
            .catch(() => clearToken())
            .finally(() => setCargando(false));
    }, []);

    // Los permisos de un rol pueden cambiar mientras la persona trabaja. Se vuelven a leer al volver a la pestaña y cada
    // 30 segundos, para que el menú y los botones sigan lo que el administrador definió sin cerrar sesión.
    const hayUsuario = !!user;
    useEffect(() => {
        if (!hayUsuario) return undefined;

        let activo = true;
        async function refrescarPerfil() {
            try {
                const perfil = await obtenerPerfil();
                if (!activo) return;
                setUser((actual) => {
                    if (!actual) return actual;
                    const nuevo = buildUser(perfil);
                    const igual = nuevo.role === actual.role && JSON.stringify(nuevo.permisos) === JSON.stringify(actual.permisos);
                    return igual ? actual : { ...actual, ...nuevo };
                });
            } catch {
                // un fallo de red no cierra la sesión; si el token venció, el cliente HTTP ya lo maneja
            }
        }

        const intervalo = setInterval(refrescarPerfil, 30000);
        const alVolver = () => { if (document.visibilityState === "visible") refrescarPerfil(); };
        document.addEventListener("visibilitychange", alVolver);
        window.addEventListener("focus", alVolver);

        return () => {
            activo = false;
            clearInterval(intervalo);
            document.removeEventListener("visibilitychange", alVolver);
            window.removeEventListener("focus", alVolver);
        };
    }, [hayUsuario]);

    if (ES_RESTABLECER_PASSWORD) {
        return <RestablecerPassword />;
    }

    if (ES_RESPONDER_ENCUESTA) {
        return <ResponderEncuesta />;
    }

    if (cargando) {
        return null;
    }

    async function handleLogout() {
        cierreVoluntario.current = true;
        try {
            await logoutApi();
        } catch {
            // Si ya expiró o falla la red, igual cerramos la sesión localmente.
        }
        setUser(null);
        setSesionExpirada(false);
        setAvisoPestanas("Cerró sesión correctamente.");
    }

    const banner = avisoPestanas ? (
        <div
            role="status"
            className="fixed top-4 left-1/2 -translate-x-1/2 z-[60] px-4 py-2.5 rounded-xl text-sm shadow-lg"
            style={{ backgroundColor: "#EAF6E8", color: "#323232", border: "1px solid #2F7D28" }}
        >
            {avisoPestanas}
        </div>
    ) : null;

    if (!user) {
        return (
            <>
                {banner}
                <AvisoServidorLento />
                <Auth
                    avisoSesionExpirada={sesionExpirada}
                    onAuthSuccess={(perfil) => {
                        cierreVoluntario.current = false;
                        setSesionExpirada(false);
                        setUser(buildUser(perfil));
                    }}
                />
            </>
        );
    }

    return (
        <>
            {banner}
            <AvisoServidorLento />
            <Dashboard
                user={user}
                onLogout={handleLogout}
                onProfileUpdated={(perfil) => setUser(buildUser(perfil))}
            />
        </>
    );
}
