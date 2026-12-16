#!/usr/bin/env node
/**
 * Neutralizar-Correos.cjs
 *
 * Cambia el dominio de TODOS los correos guardados en la base (usuarios, clientes, contactos, prospectos, proveedores,
 * reportes, tickets, encuestas y la cola de envío) por uno que no existe, para que no se entregue nada a personas reales.
 * Ejemplo: admin@radifaxcr.com -> admin@radifaxcrrr.com. Detalle en Neutralizar-Correos.sql.
 *
 * Primero la vista previa (no cambia nada):
 *   node Neutralizar-Correos.cjs --servidor "localhost" --base SIGRA --vista-previa
 * Luego el cambio (exige confirmar con el nombre de la base):
 *   node Neutralizar-Correos.cjs --servidor "localhost" --base SIGRA --confirmar SIGRA
 *   node Neutralizar-Correos.cjs --servidor sigra-sql.database.windows.net --base SIGRA --usuario sigraadmin --password "CLAVE" --confirmar SIGRA
 *   (otro dominio:  --dominio otro-dominio-inexistente.com)
 *
 * IMPORTANTE: Sincronizar-BD.cjs y Reiniciar-Datos.cjs vuelven a crear las cuentas con los correos originales.
 * Este script se corre DESPUÉS de ellos, cada vez. Requiere sqlcmd (el mismo de Sincronizar-BD.cjs).
 */
const fs = require("fs");
const os = require("os");
const path = require("path");
const { execFileSync } = require("child_process");

const args = process.argv.slice(2);
const valorDe = (nombre, defecto) => {
    const i = args.indexOf(nombre);
    return i >= 0 && args[i + 1] && !args[i + 1].startsWith("--") ? args[i + 1] : defecto;
};
const SERVIDOR = valorDe("--servidor", "localhost");
const USUARIO = valorDe("--usuario", process.env.SIGRA_SQL_USUARIO);
const CLAVE = valorDe("--password", process.env.SIGRA_SQL_PASSWORD);
const BASE = valorDe("--base", "SIGRA");
const DOMINIO = valorDe("--dominio", "radifaxcrrr.com").toLowerCase();
const CONFIRMAR = valorDe("--confirmar", "");
const VISTA_PREVIA = args.includes("--vista-previa");

if (!/^[a-z0-9]([a-z0-9.-]*[a-z0-9])?\.[a-z]{2,}$/.test(DOMINIO)) {
    console.error(`El dominio "${DOMINIO}" no es válido.`);
    process.exit(1);
}

console.log(`Servidor: ${SERVIDOR}\nBase:     ${BASE}\nDominio:  @${DOMINIO}${VISTA_PREVIA ? "\nModo:     VISTA PREVIA (no cambia nada)" : ""}`);
if (!VISTA_PREVIA && CONFIRMAR !== BASE) {
    console.error(`\nEsto cambia el dominio de todos los correos de la base "${BASE}" en ${SERVIDOR} y no se puede deshacer.`);
    console.error(`Para ver primero qué cambiaría:  --vista-previa`);
    console.error(`Para continuar, agregue:        --confirmar ${BASE}`);
    process.exit(1);
}

const tmp = fs.mkdtempSync(path.join(os.tmpdir(), "sigra-correos-"));
const archivo = path.join(tmp, "Neutralizar-Correos.sql");
fs.writeFileSync(archivo, fs.readFileSync(path.join(__dirname, "Neutralizar-Correos.sql"), "utf8").replace(/^﻿/, ""));

const conexion = ["-S", SERVIDOR, "-d", BASE, ...(USUARIO ? ["-U", USUARIO, "-P", CLAVE ?? ""] : ["-E"]), "-I", "-f", "65001", "-C"];
try {
    const salida = execFileSync(
        "sqlcmd",
        [...conexion, "-b", "-W", "-s", " | ", "-v", `Dominio=${DOMINIO}`, `SoloVista=${VISTA_PREVIA ? 1 : 0}`, "-i", archivo],
        { encoding: "utf8", maxBuffer: 64 * 1024 * 1024 }
    );
    console.log("\n" + salida.trim());
} catch (e) {
    console.error("\nNo se pudo completar (no se cambió nada):\n" + String(e.stdout || e.stderr || e.message).trim());
    process.exit(1);
} finally {
    fs.rmSync(tmp, { recursive: true, force: true });
}
