import { Suspense, useEffect, useState } from "react";
import {
    Home,
    Menu,
    X,
    Wrench,
    Radio,
    Package,
    Users,
    LayoutDashboard,
    Sparkles,
    FileText,
    Route,
    Handshake,
    Building2,
    Waves,
    LogOut,
    Unlock,
    UserCog,
} from "lucide-react";
import { MODULES } from "../data/modules";
import { irA, useRuta } from "../utils/ruta";
import {
    canAccessModule,
    canGenerateTicket,
} from "../data/roleCapabilities";
import ModuleView from "../components/ModuleView";
import IndicadoresInicio from "../components/inicio/IndicadoresInicio";
import InicioResumen from "../components/inicio/InicioResumen";
import PaginaNoEncontrada from "../components/PaginaNoEncontrada";
import AccesoDenegado from "../components/AccesoDenegado";
import LimiteErrores from "../components/LimiteErrores";

// Mientras se descarga el código de un módulo que se abre por primera vez.
function CargandoModulo() {
    return (
        <div role="status" className="flex items-center justify-center py-24 text-sm" style={{ color: "#6B7280" }}>
            <span className="mr-3 h-5 w-5 animate-spin rounded-full border-2 border-current border-t-transparent" aria-hidden="true" />
            Cargando módulo...
        </div>
    );
}
import NotificationsBell from "../components/NotificationsBell";
import IAChatPanel from "../components/IAChatPanel";
import BrandLogo from "../components/BrandLogo";
import GenerateTicketModal from "../components/GenerateTicketModal";
import DesbloquearCuentaModal from "../components/DesbloquearCuentaModal";
import PerfilModal from "../components/PerfilModal";
import ConfirmModal from "../components/ConfirmModal";
import SeguimientoTickets from "../components/tickets/SeguimientoTickets";
import { obtener as obtenerBoleta } from "../services/ticketsService";

const COLORS = {
    green: "#2F7D28",
    greenTint: "#EAF6E8",
    white: "#FFFFFF",
    charcoal: "#323232",
    muted: "#6E6E6E",
    border: "#E3E3E3",
};

const FONT =
    "'Source Serif 4', Georgia, 'Times New Roman', serif";

const ICONS = {
    usuarios: Users,
    tickets: Wrench,
    alquiler: Radio,
    inventario: Package,
    dashboard: LayoutDashboard,
    ia: Sparkles,
    contratos: FileText,
    giras: Route,
    crm: Handshake,
    clientes: Building2,
    frecuencias: Waves,
};

function createInitialModuleData() {
    return Object.fromEntries(
        MODULES.map((module) => [
            module.id,
            Array.isArray(module.tabs)
                ? Object.fromEntries(
                      module.tabs.map((tab) => [
                          tab.key,
                          tab.seed ?? [],
                      ])
                  )
                : (module.seed ?? []).map((row) =>
                    module.id === "clientes"
                        ? { ...row, activo: row.estado !== "Inactivo" }
                        : row
                ),
        ])
    );
}

function Sidebar({
    mobileOpen,
    onCloseMobile,
    active,
    onSelect,
    user,
    onRequestLogout,
    onOpenDesbloqueo,
    onOpenPerfil,
}) {
    const visibleModules = MODULES.filter((module) =>
        canAccessModule(user.permisos, module.id)
    );

    const esAdministrador =
        user.role === "Administrador del sistema";

    return (
        <aside
            className={`w-72 shrink-0 h-screen fixed md:sticky top-0 left-0 z-50 md:z-auto flex-col px-5 py-6 ${mobileOpen ? "flex" : "hidden md:flex"}`}
            style={{
                borderRight: `1px solid ${COLORS.border}`,
                backgroundColor: COLORS.white,
            }}
        >
            <div className="mb-5 px-2 [@media(max-height:800px)]:mb-3">
                <button type="button" aria-label="Cerrar menú" className="md:hidden absolute top-4 right-4" onClick={onCloseMobile}><X size={20} /></button>
            <BrandLogo compact />

                <div
                    style={{ color: COLORS.muted }}
                    className="text-xs uppercase tracking-widest mt-2"
                >
                    Portal interno
                </div>
            </div>

            <div
                className="flex items-center gap-3 px-3 py-3 mb-6 [@media(max-height:800px)]:mb-3 [@media(max-height:800px)]:py-2 rounded-lg"
                style={{
                    backgroundColor: COLORS.greenTint,
                }}
            >
                <div
                    className="w-9 h-9 rounded-full flex items-center justify-center text-xs font-semibold shrink-0"
                    style={{
                        backgroundColor: COLORS.green,
                        color: COLORS.white,
                    }}
                >
                    {user.initials}
                </div>

                <div className="min-w-0">
                    <p
                        className="text-sm truncate"
                        style={{ color: COLORS.charcoal }}
                    >
                        {user.name}
                    </p>

                    <p
                        className="text-xs leading-snug"
                        style={{ color: COLORS.muted }}
                    >
                        {user.role}
                    </p>
                </div>
            </div>

            <nav className="flex-1 min-h-0 overflow-y-auto">
                <button
                    type="button"
                    onClick={() => onSelect(null)}
                    className="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg mb-1 text-left text-sm"
                    style={{
                        backgroundColor:
                            active === null
                                ? COLORS.greenTint
                                : "transparent",
                        color:
                            active === null
                                ? COLORS.green
                                : COLORS.charcoal,
                        fontWeight:
                            active === null ? 600 : 400,
                    }}
                >
                    <Home
                        size={17}
                        color={
                            active === null
                                ? COLORS.green
                                : COLORS.muted
                        }
                    />
                    Inicio
                </button>

                {visibleModules.map((module) => {
                    const Icon = ICONS[module.id];
                    const isActive =
                        active === module.id;

                    return (
                        <button
                            key={module.id}
                            type="button"
                            onClick={() =>
                                onSelect(module.id)
                            }
                            className="w-full flex items-start gap-3 px-3 py-2.5 rounded-lg mb-1 text-left text-sm leading-snug"
                            style={{
                                backgroundColor: isActive
                                    ? COLORS.greenTint
                                    : "transparent",
                                color: isActive
                                    ? COLORS.green
                                    : COLORS.charcoal,
                                fontWeight: isActive
                                    ? 600
                                    : 400,
                            }}
                        >
                            <Icon
                                size={17}
                                className="mt-0.5 shrink-0"
                                color={
                                    isActive
                                        ? COLORS.green
                                        : COLORS.muted
                                }
                            />

                            {module.label}
                        </button>
                    );
                })}
            </nav>

            {esAdministrador && (
                <div
                    className="pt-3 mt-3"
                    style={{
                        borderTop: `1px solid ${COLORS.border}`,
                    }}
                >
                    <button
                        type="button"
                        onClick={onOpenDesbloqueo}
                        className="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-left text-sm"
                        style={{ color: COLORS.charcoal }}
                    >
                        <Unlock
                            size={17}
                            color={COLORS.muted}
                        />
                        Desbloquear cuenta
                    </button>
                </div>
            )}

            <div
                className="pt-3 mt-2"
                style={{
                    borderTop: `1px solid ${COLORS.border}`,
                }}
            >
                <button
                    type="button"
                    onClick={onOpenPerfil}
                    className="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-left text-sm"
                    style={{ color: COLORS.charcoal }}
                >
                    <UserCog
                        size={17}
                        color={COLORS.muted}
                    />
                    Mi perfil
                </button>

                <button
                    type="button"
                    onClick={onRequestLogout}
                    className="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-left text-sm"
                    style={{ color: COLORS.muted }}
                >
                    <LogOut
                        size={17}
                        color={COLORS.muted}
                    />
                    Cerrar sesión
                </button>
            </div>
        </aside>
    );
}

function Welcome({ user, notice, onGenerateTicket, onNavegar }) {
    const [ticketModalOpen, setTicketModalOpen] = useState(false);

    return (
        <main className="flex-1 min-w-0 overflow-y-auto">
            <div className="max-w-6xl mx-auto px-5 md:px-10 pt-24 md:pt-10 pb-28">
                {notice && (
                    <div
                        role="status"
                        className="rounded-xl px-4 py-3 mb-6 text-sm"
                        style={{ backgroundColor: COLORS.greenTint, color: COLORS.charcoal, border: `1px solid ${COLORS.green}` }}
                    >
                        {notice}
                    </div>
                )}

                <InicioResumen
                    user={user}
                    puedeRegistrarBoleta={canGenerateTicket(user)}
                    onRegistrarBoleta={() => setTicketModalOpen(true)}
                    onNavegar={onNavegar}
                />

                <SeguimientoTickets
                    onVerBoleta={canAccessModule(user.permisos, "tickets")
                        ? (texto) => onNavegar({ moduleId: "tickets", filtro: { texto } })
                        : undefined}
                />

                <IndicadoresInicio user={user} onOpenModule={(moduleId) => onNavegar({ moduleId })} />
            </div>

            <GenerateTicketModal
                open={ticketModalOpen}
                user={user}
                onClose={() => setTicketModalOpen(false)}
                onGenerate={onGenerateTicket}
            />
        </main>
    );
}

export default function Dashboard({
    user,
    onLogout,
    onProfileUpdated,
}) {
    // El módulo abierto sale de la dirección del navegador.
    const [segmento] = useRuta();
    const active = MODULES.some((module) => module.id === segmento) ? segmento : null;
    // Una dirección que no corresponde a ningún módulo no abre el inicio en silencio: muestra "Página no encontrada".
    const rutaInexistente = !!segmento && !active;
    // Escribir la dirección de un módulo sin permiso muestra "Acceso denegado" (el servidor también lo rechaza).
    const sinPermiso = !!active && !canAccessModule(user.permisos, active);
    const setActive = (moduleId) => irA(moduleId ? `/${moduleId}` : "/");
    const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
    const [notice, setNotice] = useState("");
    useEffect(() => { if (!notice) return; const t = setTimeout(() => setNotice(""), 8000); return () => clearTimeout(t); }, [notice]);
    const [moduleData, setModuleData] = useState(
        createInitialModuleData
    );
    const [desbloqueoModalOpen, setDesbloqueoModalOpen] =
        useState(false);
    const [logoutModalOpen, setLogoutModalOpen] =
        useState(false);
    const [perfilModalOpen, setPerfilModalOpen] =
        useState(false);
    // Destino que pide una notificación de la campana: { moduleId, tab, id, nonce }. El nonce hace que repetir el mismo
    // destino vuelva a navegar aunque el módulo ya esté abierto.
    const [navTarget, setNavTarget] = useState(null);

    function handleNavigate(target) {
        if (!target?.moduleId) return;
        irA(`/${target.moduleId}`);
        // La dirección de una boleta usa su número, nunca el identificador interno.
        if (target.moduleId === "tickets" && target.id) {
            obtenerBoleta(target.id).then((b) => irA(`/tickets/${b.numeroBoleta}`)).catch(() => {});
        }
        setNavTarget({ ...target, nonce: Date.now() });
        setMobileMenuOpen(false);
        setNotice("");
    }

    const currentModule =
        MODULES.find(
            (module) => module.id === active && !sinPermiso
        ) ?? null;

    function updateModuleData(moduleId, updater) {
        setModuleData((currentData) => {
            const currentModuleData =
                currentData[moduleId];

            return {
                ...currentData,
                [moduleId]:
                    typeof updater === "function"
                        ? updater(currentModuleData)
                        : updater,
            };
        });
    }

    function handleGenerateTicket(boleta) {
        setNotice(`La boleta ${boleta.numeroBoleta} fue registrada correctamente y quedó en estado ${boleta.estado}.${boleta.codigoCorto || boleta.codigoSeguimiento ? ` Código de seguimiento para el cliente: ${boleta.codigoCorto || boleta.codigoSeguimiento}.` : ""}`);
        irA(boleta.numeroBoleta ? `/tickets/${boleta.numeroBoleta}` : "/tickets");
    }

    return (
        <div
            style={{ fontFamily: FONT }}
            className="min-h-screen w-full flex bg-white"
        >
            <button type="button" aria-label="Abrir menú" aria-expanded={mobileMenuOpen} className="md:hidden fixed top-6 left-5 z-40 p-2 rounded-lg border bg-white" onClick={() => setMobileMenuOpen(true)}><Menu size={20} /></button>
            {mobileMenuOpen && <button type="button" aria-label="Cerrar menú lateral" className="md:hidden fixed inset-0 bg-black/30 z-40" onClick={() => setMobileMenuOpen(false)} />}
            <Sidebar
                mobileOpen={mobileMenuOpen}
                onCloseMobile={() => setMobileMenuOpen(false)}
                active={active}
                onSelect={(moduleId) => {
                    setActive(moduleId);
                    setNavTarget(null);
                    setMobileMenuOpen(false);
                    setNotice("");
                }}
                user={user}
                onRequestLogout={() => setLogoutModalOpen(true)}
                onOpenDesbloqueo={() => setDesbloqueoModalOpen(true)}
                onOpenPerfil={() => setPerfilModalOpen(true)}
            />

            {currentModule ? (
                <LimiteErrores clave={active}>
                <Suspense fallback={<CargandoModulo />}>
                    <ModuleView
                        key={currentModule.id}
                        module={currentModule}
                        Icon={ICONS[currentModule.id]}
                        user={user}
                        allModuleData={moduleData}
                        moduleData={
                            moduleData[currentModule.id]
                        }
                        onModuleDataChange={(updater) =>
                            updateModuleData(
                                currentModule.id,
                                updater
                            )
                        }
                        navTarget={navTarget?.moduleId === currentModule.id ? navTarget : null}
                        onNavigate={handleNavigate}
                    />
                </Suspense>
                </LimiteErrores>
            ) : sinPermiso ? (
                <AccesoDenegado modulo={MODULES.find((m) => m.id === active)?.label} onVolver={() => setActive(null)} />
            ) : rutaInexistente ? (
                <PaginaNoEncontrada ruta={window.location.pathname} onVolver={() => setActive(null)} />
            ) : (
                <Welcome
                    user={user}
                    notice={notice}
                    onGenerateTicket={handleGenerateTicket}
                    onNavegar={handleNavigate}
                />
            )}

            {currentModule && notice && (
                <div
                    role="status"
                    className="fixed top-4 left-1/2 -translate-x-1/2 z-[60] max-w-xl w-[calc(100%-2rem)] rounded-xl px-4 py-3 text-sm shadow-lg"
                    style={{ backgroundColor: COLORS.greenTint, color: COLORS.charcoal, border: `1px solid ${COLORS.green}` }}
                >
                    {notice}
                </div>
            )}

            <NotificationsBell role={user.role} onNavigate={handleNavigate} />
            <IAChatPanel user={user} />

            <DesbloquearCuentaModal
                open={desbloqueoModalOpen}
                onClose={() => setDesbloqueoModalOpen(false)}
            />

            <PerfilModal
                open={perfilModalOpen}
                onClose={() => setPerfilModalOpen(false)}
                onProfileUpdated={onProfileUpdated}
                onLogout={onLogout}
            />

            <ConfirmModal
                open={logoutModalOpen}
                title="Cerrar sesión"
                message="¿Seguro que desea cerrar la sesión? Deberá volver a iniciar sesión para continuar usando la plataforma."
                confirmLabel="Cerrar sesión"
                cancelLabel="Cancelar"
                onCancel={() => setLogoutModalOpen(false)}
                onConfirm={() => {
                    setLogoutModalOpen(false);
                    irA("/");
                    onLogout();
                }}
            />
        </div>
    );
}