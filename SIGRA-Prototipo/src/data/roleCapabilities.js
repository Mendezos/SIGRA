import { esRolBase } from "../utils/roles";

const ALL_MODULES = [
    "usuarios",
    "tickets",
    "alquiler",
    "inventario",
    "dashboard",
    "ia",
    "contratos",
    "giras",
    "crm",
    "clientes",
    "frecuencias",
];

const FULL_ACTIONS = {
    view: true,
    create: true,
    edit: true,
    deactivate: true,
};

const VIEW_ONLY = {
    view: true,
    create: false,
    edit: false,
    deactivate: false,
};

const NO_ACCESS = {
    view: false,
    create: false,
    edit: false,
    deactivate: false,
};

export const ROLE_CAPABILITIES = {
    Recepcionista: {
        moduleIds: ["tickets"],
        canGenerateTicket: true,
        canAssignTechnician: false,
        canRescheduleGiras: false,
        quickModules: ["tickets"],
        reportTypes: [],
        moduleActions: { tickets: { view: true, create: true, edit: true, deactivate: false } },
    },
    "Administrador del sistema": {
        moduleIds: ALL_MODULES,
        fullAccess: true,
        canGenerateTicket: true,
        canAssignTechnician: true,
        canRescheduleGiras: true,
        quickModules: ["usuarios", "tickets", "dashboard"],
        reportTypes: [
            "Contratos por vencer",
            "Servicios facturados",
            "Bitácora de tickets",
            "Carga de trabajo por técnico",
            "Giras y mantenimientos",
            "Valorización de inventario",
            "Frecuencias próximas a vencer",
            "Seguimiento de prospectos",
        ],
    },

    Gerente: {
        moduleIds: [
            "usuarios",
            "tickets",
            "alquiler",
            "inventario",
            "dashboard",
            "contratos",
            "giras",
            "crm",
            "clientes",
            "frecuencias",
        ],
        canGenerateTicket: false,
        canAssignTechnician: false,
        canRescheduleGiras: false,
        quickModules: ["dashboard", "contratos", "inventario"],
        reportTypes: [
            "Contratos por vencer",
            "Servicios facturados",
            "Valorización de inventario",
        ],
        moduleActions: {},
    },

    "Coordinador técnico": {
        moduleIds: [
            "tickets",
            "alquiler",
            "inventario",
            "dashboard",
            "giras",
            "clientes",
        ],
        canGenerateTicket: true,
        canAssignTechnician: true,
        canRescheduleGiras: true,
        quickModules: ["tickets", "giras", "inventario"],
        reportTypes: [
            "Bitácora de tickets",
            "Carga de trabajo por técnico",
            "Giras y mantenimientos",
        ],
        moduleActions: {
            tickets: {
                create: true,
                edit: true,
                deactivate: true,
            },
            inventario: {
                create: true,
                edit: true,
            },
            giras: {
                create: true,
                edit: true,
                deactivate: true,
            },
        },
    },

    Técnico: {
        moduleIds: [
            "tickets",
            "alquiler",
            "inventario",
            "dashboard",
            "giras",
        ],
        canGenerateTicket: true,
        canAssignTechnician: false,
        canRescheduleGiras: false,
        quickModules: ["tickets", "inventario", "alquiler"],
        reportTypes: [
            "Mis tickets asignados",
            "Inventario y baterías",
        ],
        moduleActions: {
            tickets: {
                create: true,
                edit: true,
            },
            inventario: {
                create: true,
                edit: true,
            },
        },
    },

    "Vendedor / Ejecutivo de cuenta": {
        moduleIds: [
            "alquiler",
            "dashboard",
            "contratos",
            "giras",
            "crm",
            "clientes",
            "frecuencias",
        ],
        canGenerateTicket: false,
        canAssignTechnician: false,
        canRescheduleGiras: false,
        quickModules: ["crm", "contratos", "frecuencias"],
        reportTypes: [
            "Contratos por vencer",
            "Frecuencias próximas a vencer",
            "Seguimiento de prospectos",
        ],
        moduleActions: {
            alquiler: {
                create: true,
                edit: true,
            },
            contratos: {
                create: true,
                edit: true,
            },
            crm: {
                create: true,
                edit: true,
                deactivate: true,
            },
            clientes: {
                create: true,
                edit: true,
                deactivate: true,
            },
            frecuencias: {
                create: true,
                edit: true,
            },
        },
    },
};

// IdModulo debe coincidir con el seed de BD (SIGRA.BD/Script.PostDeployment.sql)
export const MODULE_KEY_TO_ID = {
    usuarios: 1,
    tickets: 2,
    alquiler: 3,
    inventario: 4,
    dashboard: 5,
    ia: 6,
    contratos: 7,
    giras: 8,
    crm: 9,
    clientes: 10,
    frecuencias: 11,
};

export function getRoleCapabilities(role) {
    return (
        ROLE_CAPABILITIES[role] ?? {
            moduleIds: [],
            quickModules: [],
            reportTypes: [],
            canGenerateTicket: false,
            canAssignTechnician: false,
            canRescheduleGiras: false,
            moduleActions: {},
        }
    );
}

// GUA-013: los módulos visibles ahora vienen del login/perfil real (Permisos por IdModulo),
// no de una tabla de roles quemada en el frontend.
export function canAccessModule(permisos, moduleId) {
    const idModulo = MODULE_KEY_TO_ID[moduleId];
    if (!idModulo || !Array.isArray(permisos)) return false;
    return permisos.some((p) => p.idModulo === idModulo && p.lectura);
}

// Lo que la persona puede hacer en un módulo. La matriz de "Roles y permisos" (Lectura, Escritura, Edición, Eliminación)
// siempre manda: quitar un permiso lo oculta. Los roles base además conservan lo que sus historias permiten; un rol
// creado por el administrador se rige solo por la matriz.
export function getModulePermissions(user, moduleId) {
    const idModulo = MODULE_KEY_TO_ID[moduleId];
    const permiso = (user?.permisos ?? []).find((p) => p.idModulo === idModulo);
    const matriz = {
        view: !!permiso?.lectura,
        create: !!permiso?.escritura,
        edit: !!permiso?.edicion,
        deactivate: !!permiso?.eliminacion,
    };

    if (!esRolBase(user?.role)) {
        return matriz;
    }

    const capabilities = getRoleCapabilities(user.role);
    let base;
    if (!capabilities.moduleIds.includes(moduleId)) base = NO_ACCESS;
    else if (capabilities.fullAccess) base = FULL_ACTIONS;
    else base = { ...VIEW_ONLY, ...(capabilities.moduleActions?.[moduleId] ?? {}) };

    return {
        view: base.view && matriz.view,
        create: base.create && matriz.create,
        edit: base.edit && matriz.edit,
        deactivate: base.deactivate && matriz.deactivate,
    };
}

export function getReportTypes(role) {
    return getRoleCapabilities(role).reportTypes;
}

export function getQuickModuleIds(role) {
    return getRoleCapabilities(role).quickModules;
}

// Registrar boletas lo hacen administración, coordinación y recepción, y solo si su rol tiene Escritura en Tickets.
export function canGenerateTicket(user) {
    const escritura = (user?.permisos ?? []).some((p) => p.idModulo === MODULE_KEY_TO_ID.tickets && p.escritura);
    return escritura && ["Administrador del sistema", "Coordinador técnico", "Recepcionista"].includes(user?.role);
}

// El panel de giras del dashboard es para quien planifica y supervisa las giras.
export function canViewGirasDashboard(role) {
    return ["Administrador del sistema", "Coordinador técnico", "Gerente"].includes(role);
}

export function canAssignTechnician(role) {
    return getRoleCapabilities(role).canAssignTechnician;
}

export function canRescheduleGiras(user) {
    const edicion = (user?.permisos ?? []).some((p) => p.idModulo === MODULE_KEY_TO_ID.giras && p.edicion);
    if (!esRolBase(user?.role)) return edicion;
    return getRoleCapabilities(user.role).canRescheduleGiras && edicion;
}