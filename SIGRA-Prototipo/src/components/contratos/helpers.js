import { tienePermiso } from "../inventario/helpers";
import { rolPermitido } from "../../utils/roles";

const MODULO_CONTRATOS = 7;

// Las plantillas las administra el administrador; vendedores y gerencia las consultan.
export const puedeAdministrarPlantillas = (user) => rolPermitido(user.role, ["administrador del sistema"]) && tienePermiso(user, MODULO_CONTRATOS, "escritura");
export const puedeVerPlantillas = (user) =>
    rolPermitido(user.role, ["administrador del sistema", "vendedor / ejecutivo de cuenta", "gerente"]) && tienePermiso(user, MODULO_CONTRATOS, "lectura");
