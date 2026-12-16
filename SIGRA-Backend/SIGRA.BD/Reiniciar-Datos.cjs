#!/usr/bin/env node
/**
 * Reiniciar-Datos.cjs
 *
 * Borra la INFORMACIÓN de las tablas de la base (no la base ni su estructura) y deja las cuentas de usuario de prueba.
 * Después se cargan los datos de demostración con Cargar-DatosDemo.cjs.
 *
 * Es DESTRUCTIVO, por eso exige confirmar escribiendo el nombre de la base:
 *   node Reiniciar-Datos.cjs --servidor "localhost\SQLEXPRESS" --base SIGRA --confirmar SIGRA
 *   node Reiniciar-Datos.cjs --servidor sigra-sql.database.windows.net --base SIGRA --usuario sigraadmin --password "CLAVE" --confirmar SIGRA
 *
 * Qué se conserva y qué se borra: ver el encabezado de Reiniciar-Datos.sql.
 * Requiere sqlcmd (el mismo de Sincronizar-BD.cjs). La base debe estar sincronizada antes (Sincronizar-BD.cjs).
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
const CONFIRMAR = valorDe("--confirmar", "");

console.log(`Servidor: ${SERVIDOR}\nBase:     ${BASE}`);
if (CONFIRMAR !== BASE) {
    console.error(`\nEsto BORRA los datos de las tablas de la base "${BASE}" en ${SERVIDOR}.`);
    console.error(`Para continuar, agregue:  --confirmar ${BASE}`);
    process.exit(1);
}

const tmp = fs.mkdtempSync(path.join(os.tmpdir(), "sigra-reinicio-"));
const archivo = path.join(tmp, "Reiniciar-Datos.sql");
fs.writeFileSync(archivo, fs.readFileSync(path.join(__dirname, "Reiniciar-Datos.sql"), "utf8").replace(/^﻿/, ""));

const conexion = ["-S", SERVIDOR, "-d", BASE, ...(USUARIO ? ["-U", USUARIO, "-P", CLAVE ?? ""] : ["-E"]), "-I", "-f", "65001", "-C"];
try {
    const salida = execFileSync("sqlcmd", [...conexion, "-b", "-i", archivo], { encoding: "utf8", maxBuffer: 64 * 1024 * 1024 });
    console.log(salida.trim());
    const cuentas = execFileSync("sqlcmd", [...conexion, "-h", "-1", "-W", "-s", " | ", "-Q",
        "SET NOCOUNT ON; SELECT u.Correo, r.Nombre, CASE u.Activo WHEN 1 THEN 'activa' ELSE 'inactiva' END FROM Usuario u JOIN Rol r ON r.IdRol = u.IdRol ORDER BY r.Nombre, u.Correo"],
        { encoding: "utf8" });
    console.log("\nCuentas que quedaron:\n" + cuentas.trim());

    // El cargador de datos de prueba se apoya en la base de ejemplo (clientes, equipos, prospectos, facturas...).
    // Se vuelve a sembrar aquí con los mismos scripts idempotentes que usa Sincronizar-BD.cjs.
    for (const [titulo, nombreArchivo] of [["Base de ejemplo (Script.PostDeployment.sql)", "Script.PostDeployment.sql"], ["Datos de prueba de CRM y facturación (Datos-Prueba-Sprint3.sql)", "Datos-Prueba-Sprint3.sql"]]) {
        console.log(`\n== ${titulo}`);
        const destino = path.join(tmp, nombreArchivo);
        fs.writeFileSync(destino, fs.readFileSync(path.join(__dirname, nombreArchivo), "utf8").replace(/^\uFEFF/, ""));
        let texto = "";
        try { texto = execFileSync("sqlcmd", [...conexion, "-i", destino], { encoding: "utf8", maxBuffer: 64 * 1024 * 1024 }); }
        catch (e) { texto = String(e.stdout || "") + String(e.stderr || e.message); }
        const errores = texto.split(/\r?\n/).filter((l) => /^(Msg|Mensaje) \d+, (Level|Nivel) (1[1-9]|2\d)/.test(l));
        console.log(errores.length ? "aplicados con avisos:\n  " + errores.slice(0, 5).join("\n  ") : "aplicados");
    }
    console.log("\nSiguiente paso: node Cargar-DatosDemo.cjs --api <URL de la API>/api");
} catch (e) {
    console.error("\nNo se pudo reiniciar (no se cambió nada):\n" + String(e.stdout || e.stderr || e.message).trim());
    process.exit(1);
} finally {
    fs.rmSync(tmp, { recursive: true, force: true });
}
