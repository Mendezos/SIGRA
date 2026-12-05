// Roles que trae el sistema (los mismos que siembra la base de datos). Cualquier otro rol lo creó el administrador
// en "Roles y permisos" y se rige únicamente por su matriz de permisos.
export const quitarTildes = (texto = "") =>
    String(texto).normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase().trim();

export const ROLES_BASE = [
    "Administrador del sistema",
    "Gerente",
    "Coordinador técnico",
    "Técnico",
    "Vendedor / Ejecutivo de cuenta",
    "Recepcionista",
];

const BASE_NORMALIZADOS = new Set(ROLES_BASE.map(quitarTildes));

export const esRolBase = (rol) => BASE_NORMALIZADOS.has(quitarTildes(rol));

// Regla "el rol que la historia permite": los roles base la respetan; un rol creado por el administrador la
// deja pasar y decide solo la matriz de permisos.
export const rolPermitido = (rol, permitidos) => !esRolBase(rol) || permitidos.map(quitarTildes).includes(quitarTildes(rol));
