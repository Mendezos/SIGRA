#!/usr/bin/env node
/*
 * Carga los datos de demostración de los módulos del Sprint 2 (Inventario, Alquiler, Frecuencias y Tickets).
 *
 * Usa la propia API del sistema, así que los datos nacen con sus validaciones, estados, bitácoras y auditoría.
 * Se puede ejecutar varias veces: lo que ya existe se omite.
 *
 * Requisitos: la base sincronizada (Sincronizar-BD.cjs), la API corriendo y Node 18 o superior.
 *   node Cargar-DatosDemo.cjs                       (API en http://localhost:5044/api)
 *   node Cargar-DatosDemo.cjs --api http://localhost:5044/api --solo tickets
 *
 * Etapas: inventario, contratos, baterias, repetidoras, contactos, frecuencias, tickets, giras, girasexpress, stock, demo
 * Usa las cuentas de prueba que documenta LEEME.md.
 */

const argumentos = process.argv.slice(2);
const opcion = (nombre, porDefecto) => {
    const i = argumentos.indexOf(`--${nombre}`);
    return i >= 0 ? argumentos[i + 1] : porDefecto;
};
const API = opcion("api", process.env.SIGRA_API ?? "http://localhost:5044/api");
const SOLO = opcion("solo", "").split(",").map((s) => s.trim()).filter(Boolean);
const corre = (etapa) => SOLO.length === 0 || SOLO.includes(etapa);

// Cuentas de prueba (las deja Reiniciar-Datos.cjs / Script.PostDeployment.sql). Todas usan la misma contraseña de prueba.
// Si se cambió alguna (por ejemplo en Azure), se indica sin tocar el archivo:
//   SIGRA_CLAVE_TODAS=... (la misma para todas)  o  SIGRA_CLAVE_ADMIN, SIGRA_CLAVE_COORDINADOR, SIGRA_CLAVE_RICARDO,
//   SIGRA_CLAVE_IGNACIO, SIGRA_CLAVE_VENDEDOR, SIGRA_CLAVE_RECEPCION (una por cuenta).
// La contraseña inicial de las cuentas no se guarda en el repositorio: se pasa en la variable SIGRA_CLAVE_PRUEBA.
const CLAVE_PRUEBA = process.env.SIGRA_CLAVE_PRUEBA;
if (!CLAVE_PRUEBA) {
    console.error("Falta la variable SIGRA_CLAVE_PRUEBA con la contraseña inicial de las cuentas (pídala al equipo).");
    process.exit(1);
}
const CLAVES_BASE = {
    admin: ["admin@radifaxcr.com", CLAVE_PRUEBA],
    coordinador: ["andres.vargas@radifaxcr.com", CLAVE_PRUEBA],
    ricardo: ["ricardo.infante@radifaxcr.com", CLAVE_PRUEBA],
    ignacio: ["ignacio.lopez@radifaxcr.com", CLAVE_PRUEBA],
    vendedor: ["kimberly.sanchez@radifaxcr.com", CLAVE_PRUEBA],
    henry: ["henry.ortiz@radifaxcr.com", CLAVE_PRUEBA],
    recepcion: ["maria.ceciliano@radifaxcr.com", CLAVE_PRUEBA],
};
const clave = (rol) => process.env[`SIGRA_CLAVE_${rol.toUpperCase()}`] ?? process.env.SIGRA_CLAVE_TODAS ?? CLAVES_BASE[rol][1];
const CUENTAS = Object.fromEntries(Object.entries(CLAVES_BASE).map(([rol, [correo]]) => [rol, [correo, clave(rol)]]));

// ---------- Utilidades ----------
const sesiones = {};
async function cabeceras(rol, json = true) {
    if (!sesiones[rol]) {
        const [correo, password] = CUENTAS[rol];
        const r = await fetch(`${API}/auth/login`, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ correo, password }) });
        const j = await r.json().catch(() => ({}));
        if (!j.token) throw new Error(`No se pudo iniciar sesión como ${rol} (${r.status}): ${j.mensaje ?? ""}`);
        sesiones[rol] = j.token;
    }
    return json ? { Authorization: `Bearer ${sesiones[rol]}`, "Content-Type": "application/json" } : { Authorization: `Bearer ${sesiones[rol]}` };
}

async function llamar(rol, metodo, ruta, cuerpo) {
    const formulario = typeof FormData !== "undefined" && cuerpo instanceof FormData;
    const r = await fetch(`${API}${ruta}`, {
        method: metodo,
        headers: await cabeceras(rol, !formulario),
        body: cuerpo === undefined ? undefined : formulario ? cuerpo : JSON.stringify(cuerpo),
    });
    const texto = await r.text();
    let datos = null;
    try { datos = texto ? JSON.parse(texto) : null; } catch { datos = texto; }
    if (!r.ok) {
        const detalle = datos?.mensaje ?? datos?.title ?? (typeof datos === "string" ? datos : "");
        const errores = datos?.errores?.length ? ` (${datos.errores.join("; ")})` : "";
        const error = new Error(`${metodo} ${ruta} -> ${r.status} ${detalle}${errores}`);
        error.estado = r.status;
        error.datos = datos;
        throw error;
    }
    return datos;
}

const sinTildes = (t) => String(t ?? "").normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase();
const hoy = new Date();
const iso = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
const dias = (n) => { const d = new Date(hoy); d.setDate(d.getDate() + n); return iso(d); };
// hace `a` años y `m` meses, más `d` días (puede ser negativo)
const hace = ({ a = 0, m = 0, d = 0 }) => { const f = new Date(hoy); f.setFullYear(f.getFullYear() - a); f.setMonth(f.getMonth() - m); f.setDate(f.getDate() + d); return iso(f); };

const resumen = { creado: 0, omitido: 0, fallo: 0 };
const fallos = [];
async function paso(descripcion, accion) {
    try {
        const r = await accion();
        if (r === "omitido") { resumen.omitido += 1; console.log(`  · ${descripcion} (ya existía)`); }
        else { resumen.creado += 1; console.log(`  ✔ ${descripcion}`); }
        return r;
    } catch (e) {
        resumen.fallo += 1;
        fallos.push(`${descripcion}: ${e.message}`);
        console.log(`  ✖ ${descripcion}\n      ${e.message}`);
        return null;
    }
}
const titulo = (t) => console.log(`\n== ${t}`);

// Archivos de ejemplo para los documentos adjuntos: un PDF de una página con texto y una imagen PNG, ambos válidos.
function crearPdf(titulo, lineas = []) {
    const limpiar = (s) => String(s).replace(/\\/g, "\\\\").replace(/\(/g, "\\(").replace(/\)/g, "\\)");
    const texto = (x, y, tam, negrita, s) => `BT /${negrita ? "F2" : "F1"} ${tam} Tf ${x} ${y} Td (${limpiar(s)}) Tj ET\n`;
    let c = "0.149 0.416 0.129 rg 0 806 595 36 re f\n1 1 1 rg\n" + texto(40, 819, 14, true, "RADIFAX");
    c += "0.2 0.2 0.2 rg\n" + texto(40, 760, 18, true, titulo) + texto(40, 738, 9, false, "Documento de ejemplo generado para la demostracion del sistema SIGRA.");
    lineas.forEach((l, i) => { c += texto(40, 700 - i * 18, 11, false, l); });
    c += "0.5 0.5 0.5 RG 40 120 m 250 120 l S 330 120 m 540 120 l S\n" + texto(40, 106, 9, false, "Radifax S.A.") + texto(330, 106, 9, false, "Cliente");
    const cuerpo = Buffer.from(c, "latin1");
    const objetos = [
        "<< /Type /Catalog /Pages 2 0 R >>",
        "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
        "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>",
        "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
        "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",
        `<< /Length ${cuerpo.length} >>\nstream\n${cuerpo.toString("latin1")}endstream`,
    ];
    let salida = "%PDF-1.4\n";
    const posiciones = objetos.map((o, i) => { const p = Buffer.byteLength(salida, "latin1"); salida += `${i + 1} 0 obj\n${o}\nendobj\n`; return p; });
    const xref = Buffer.byteLength(salida, "latin1");
    salida += `xref\n0 ${objetos.length + 1}\n0000000000 65535 f \n` + posiciones.map((p) => String(p).padStart(10, "0") + " 00000 n \n").join("");
    salida += `trailer\n<< /Size ${objetos.length + 1} /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF\n`;
    return Buffer.from(salida, "latin1");
}
const PDF = (texto) => crearPdf(texto, ["Copia digital del documento firmado por las partes.", "Radifax S.A. - Alquiler de equipos de radiocomunicacion.", "", "Fecha de carga: " + new Date().toLocaleDateString("es-CR")]);

function crearPng(ancho = 480, alto = 270) {
    const zlib = require("zlib");
    const filas = [];
    for (let y = 0; y < alto; y++) {
        const fila = [0];
        for (let x = 0; x < ancho; x++) {
            const borde = x < 6 || y < 6 || x >= ancho - 6 || y >= alto - 6;
            const banda = y > alto / 2 - 3 && y < alto / 2 + 3 && x > 60 && x < ancho - 60;
            fila.push(...(borde || banda ? [38, 106, 33] : [234, 246, 232]));
        }
        filas.push(Buffer.from(fila));
    }
    const crc = (buf) => { let c, tabla = []; for (let n = 0; n < 256; n++) { c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; tabla[n] = c >>> 0; } c = 0xffffffff; for (const b of buf) c = tabla[(c ^ b) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
    const bloque = (tipo, datos) => { const largo = Buffer.alloc(4); largo.writeUInt32BE(datos.length); const cuerpo = Buffer.concat([Buffer.from(tipo, "latin1"), datos]); const suma = Buffer.alloc(4); suma.writeUInt32BE(crc(cuerpo)); return Buffer.concat([largo, cuerpo, suma]); };
    const cab = Buffer.alloc(13); cab.writeUInt32BE(ancho, 0); cab.writeUInt32BE(alto, 4); cab[8] = 8; cab[9] = 2;
    return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), bloque("IHDR", cab), bloque("IDAT", zlib.deflateSync(Buffer.concat(filas))), bloque("IEND", Buffer.alloc(0))]);
}
const PNG = crearPng();
const archivo = (buffer, nombre, tipo) => new File([buffer], nombre, { type: tipo });

// ---------- Datos ----------
// Los identificadores de categorías y proveedores cambian de una base a otra: se buscan por nombre.
const CATEGORIA_NOMBRE = { portatil: "Radio portátil", movil: "Radio móvil", repetidora: "Repetidora" };
const CATEGORIA = {};
const PROVEEDOR = {};
async function resolverCatalogos() {
    const categorias = await llamar("admin", "GET", "/inventario/categorias");
    for (const [clave, nombre] of Object.entries(CATEGORIA_NOMBRE)) {
        const c = categorias.find((x) => sinTildes(x.nombre) === sinTildes(nombre));
        if (!c) throw new Error(`No existe la categoría ${nombre}`);
        CATEGORIA[clave] = c.idCategoria;
    }
    const proveedores = await llamar("admin", "GET", "/inventario/proveedores");
    for (const marca of ["Motorola", "Kenwood"]) {
        const p = proveedores.find((x) => sinTildes(x.nombre).includes(sinTildes(marca)));
        if (!p) throw new Error(`No existe un proveedor de ${marca}`);
        PROVEEDOR[marca] = p.idProveedor;
    }
}

const EQUIPOS = () => [
    ...[1, 2, 3, 4, 5, 6].map((n) => ({ serie: `SN-6100${n}`, cat: CATEGORIA.portatil, marca: "Motorola", modelo: "CP200", desc: "Radio portátil analógico UHF, 16 canales", costo: 145000 })),
    ...[1, 2, 3, 4, 5, 6].map((n) => ({ serie: `SN-6200${n}`, cat: CATEGORIA.portatil, marca: "Kenwood", modelo: "TK-3170", desc: "Radio portátil UHF 400-470 MHz, 16 canales", costo: 132000 })),
    ...[1, 2, 3].map((n) => ({ serie: `SN-6300${n}`, cat: CATEGORIA.portatil, marca: "Kenwood", modelo: "TK-3401", desc: "Radio portátil UHF, 4 W, resistente al agua", costo: 158000 })),
    ...[1, 2, 3, 4, 5, 6].map((n) => ({ serie: `SN-6400${n}`, cat: CATEGORIA.movil, marca: "Motorola", modelo: "DGM4100", desc: "Radio móvil digital para vehículo, pantalla a color", costo: 295000 })),
    ...[1, 2, 3, 4, 5, 6].map((n) => ({ serie: `SN-7800${n}`, cat: CATEGORIA.repetidora, marca: "Motorola", modelo: "SLR 1000", desc: "Repetidora UHF de 40 W con duplexor integrado", costo: 1450000 })),
];

// Contratos de alquiler: cada uno pensado para mostrar un estado o escenario distinto
const CONTRATOS = [
    {
        clave: "taxis", empresa: "Cooperativa de Taxis Escazú", inicio: "2026-06-01", vence: "2027-06-01", monto: 180000, cubre: true,
        contacto: "Mario Jiménez", telefono: "2228-1100", correo: "mario@taxisescazu.example", direccion: "Escazú, San José, 200 m sur de la iglesia", plantilla: "Alquiler de radios móviles",
        series: ["SN-64001", "SN-64002", "SN-64003", "SN-64004", "SN-64005"], accesorios: [],
        condiciones: "Cinco radios móviles instalados en vehículos de la cooperativa. Incluye cobertura de reparaciones.",
    },
    {
        clave: "atlas", empresa: "Seguridad Atlas S.A.", inicio: "2025-11-01", vence: dias(60), monto: 240000, cubre: false,
        contacto: "Karla Solano", telefono: "2290-4400", correo: "karla@seguridadatlas.example", direccion: "Pavas, San José, Zona Industrial", plantilla: "Alquiler de radios portátiles",
        series: ["SN-62001", "SN-62002", "SN-62003", "SN-62004", "SN-78005"], accesorios: [["Kenwood TK-3170", "Audífono con micrófono", 4], ["Kenwood TK-3170", "Cargador de escritorio", 2]],
        condiciones: "Cuatro radios portátiles para oficiales de seguridad y una repetidora de enlace. Incluye mantenimiento preventivo trimestral.",
    },
    {
        clave: "tamarindo", empresa: "Hacienda Tamarindo", inicio: hace({ m: 11, d: -5 }), vence: dias(20), monto: 190, moneda: "USD", cubre: false,
        contacto: "Pedro Alvarado", telefono: "2653-2020", correo: "pedro@haciendatamarindo.example", direccion: "Tamarindo, Santa Cruz, Guanacaste", plantilla: "Alquiler de radios portátiles",
        series: ["SN-63001", "SN-63002", "SN-78003"], accesorios: [["Kenwood TK-3401", "Antena UHF", 2]],
        condiciones: "Radios y repetidora para la hacienda. Está por vencer en menos de 30 días.",
    },
    {
        clave: "clinica", empresa: "Clínica Santa Fe", inicio: "2025-01-10", vence: dias(-12), monto: 110000, cubre: false,
        contacto: "Dra. Lucía Brenes", telefono: "2282-7000", correo: "lbrenes@clinicasantafe.example", direccion: "Santa Ana, San José, frente al Hospital", plantilla: "Alquiler de radios portátiles",
        series: ["SN-62005", "SN-78004"], accesorios: [],
        condiciones: "Alquiler de radios portátiles para la temporada de cosecha. Entrega y retiro de equipos en finca.",
    },
    {
        clave: "mirador", empresa: "Restaurante El Mirador", inicio: "2025-11-05", vence: dias(25), monto: 70000, cubre: true,
        contacto: "Ana Villalobos", telefono: "2440-3030", correo: "ana@elmirador.example", direccion: "Atenas, Alajuela, carretera a Orotina", plantilla: "Alquiler de radios portátiles",
        series: ["SN-61001", "SN-61002"], accesorios: [["Motorola CP200", "Cargador de escritorio", 2], ["Motorola CP200", "Clip de cinturón", 2]],
        condiciones: "Dos radios portátiles para el personal del restaurante, con cargadores de escritorio.",
        renovar: { nuevaFechaVencimiento: dias(390), nuevoMonto: 76000, observacion: "Renovación por un año con ajuste del 8 %." },
    },
    {
        clave: "marina", empresa: "Marina Pez Vela", inicio: "2026-03-01", vence: "2027-03-01", monto: 60000, cubre: false,
        contacto: "Daniela Rojas", telefono: "2777-0101", correo: "daniela@pezvela.example", direccion: "Quepos, Puntarenas, Marina Pez Vela", plantilla: "Alquiler de radios portátiles",
        series: ["SN-61005", "SN-61006"], accesorios: [],
        condiciones: "Radios móviles para la flotilla de reparto. Cancelado por cierre de la sucursal del cliente.",
        cancelar: { motivo: "El cliente cerró la operación en la marina y devolvió los equipos.", penalizacionMonto: 30000, observaciones: "El cliente pagó la penalización en efectivo." },
    },
    {
        clave: "heredia", empresa: "Municipalidad de Heredia", inicio: "2026-08-01", vence: "2028-08-01", monto: 420000, cubre: true,
        contacto: "Ing. Roberto Campos", telefono: "2237-6000", correo: "rcampos@heredia.example", direccion: "Heredia centro, Palacio Municipal", plantilla: "Alquiler de repetidoras",
        series: ["SN-78001", "SN-78002"], accesorios: [],
        condiciones: "Dos repetidoras para la red de comunicaciones de la policía municipal. Incluye reparaciones.",
    },
    {
        clave: "autobuses", empresa: "Autobuses San José", inicio: dias(15), vence: dias(380), monto: 125000, cubre: false, borrador: true,
        contacto: "Fernando Quirós", telefono: "2221-5050", correo: "fquiros@autobusessj.example", direccion: "San José, Barrio México, 100 m este del Mercado", plantilla: "Alquiler de radios portátiles",
        series: ["SN-61003", "SN-61004"], accesorios: [],
        condiciones: "Radios portátiles y repetidora para la planta de producción, pendiente de firma del representante legal.",
    },
];

// Plantillas de contrato aprobadas por Radifax (GCFS-001)
const PLANTILLAS = [
    {
        nombre: "Alquiler de radios portátiles", tipo: "portatil",
        clausulas: "1. Radifax entrega los radios en buen estado y con su batería. 2. El cliente paga el precio mensual dentro de los primeros cinco días de cada mes. 3. El contrato no se puede ceder a terceros.",
        responsabilidades: "El cliente cuida los equipos, no los abre ni los repara, y avisa de inmediato si se pierden o se dañan. Las baterías se cambian según el ciclo de Radifax.",
        condicionesCancelacion: "Si el cliente cancela antes del vencimiento, paga una penalización equivalente a un mes de alquiler.",
    },
    {
        nombre: "Alquiler de radios móviles", tipo: "movil",
        clausulas: "1. Radifax instala los radios en los vehículos indicados. 2. El cliente paga el precio mensual por adelantado. 3. Los cambios de vehículo se informan por escrito.",
        responsabilidades: "El cliente mantiene los vehículos con energía estable y permite la revisión periódica de los equipos.",
        condicionesCancelacion: "La cancelación anticipada tiene una penalización de un mes de alquiler.",
    },
    {
        nombre: "Alquiler de repetidoras", tipo: "repetidora",
        clausulas: "1. Radifax instala la repetidora y su duplexor en el sitio acordado. 2. La frecuencia asignada es la que consta en la solicitud aprobada. 3. El mantenimiento preventivo es semestral.",
        responsabilidades: "El cliente da acceso al sitio, garantiza energía eléctrica y no modifica la instalación.",
        condicionesCancelacion: "La cancelación anticipada tiene una penalización de tres meses de alquiler.",
    },
];

// Documento firmado de ejemplo (el sistema valida que sea un PDF).
const pdfFirmado = (titulo) => new Blob([crearPdf("Contrato de alquiler: " + titulo, [
    "Entre Radifax S.A. y el cliente se acuerda el alquiler de los equipos detallados en el sistema.",
    "El cliente se compromete a usar los equipos unicamente para sus operaciones y a reportar danos.",
    "La vigencia, el monto mensual y las condiciones constan en el registro del contrato.",
])], { type: "application/pdf" });
function formularioActivacion(titulo, fechaFirma, fechaInicioReal) {
    const f = new FormData();
    f.append("Archivo", pdfFirmado(titulo), `contrato-firmado-${titulo.replace(/\W+/g, "-").toLowerCase()}.pdf`);
    f.append("FechaFirma", fechaFirma);
    if (fechaInicioReal) f.append("FechaInicioReal", fechaInicioReal);
    return f;
}

// Cambios de batería (cada radio con una situación distinta). 11 meses es el ciclo.
const BATERIAS = [
    { serie: "SN-62001", batería: "BAT-62001-A", fecha: "2025-11-20" }, // vencida
    { serie: "SN-62002", batería: "BAT-62002-A", fecha: hace({ m: 10, d: -12 }) }, // próxima a vencer
    { serie: "SN-62003", batería: "BAT-62003-A", fecha: hace({ m: 1 }) }, // buena
    { serie: "SN-61001", batería: "BAT-61001-A", fecha: "2025-11-10" }, // vencida
    { serie: "SN-61002", batería: "BAT-61002-A", fecha: hace({ m: 3 }) }, // buena
    { serie: "SN-63001", batería: "BAT-63001-A", fecha: hace({ m: 10, d: -20 }) }, // próxima a vencer
];

const FICHAS = [
    { serie: "SN-78001", frecuencia: "450.125 MHz", rx: "455.125 MHz", potencia: "40 W", accesorios: "Duplexor, antena colineal 6 dB, 30 m de cable coaxial", direccion: "Cerro Tures, San Rafael de Heredia, torre municipal", gps: "9.998400, -84.117300", clasificacion: "Alquilada por Radifax", checklist: "completo", docs: true },
    { serie: "SN-78002", frecuencia: "460.250 MHz", rx: "465.250 MHz", potencia: "25 W", accesorios: "Duplexor, antena direccional", direccion: "Palacio Municipal de Heredia, azotea", gps: "9.998100, -84.117000", clasificacion: "Propia del cliente", checklist: "incompleto" },
    { serie: "SN-78003", frecuencia: "155.340 MHz", rx: "159.340 MHz", potencia: "35 W", accesorios: "Duplexor, antena omnidireccional", direccion: "Mirador de Hacienda Tamarindo, Santa Cruz, Guanacaste", gps: "10.299500, -85.837900", clasificacion: "Alquilada por Radifax" },
    { serie: "SN-78004", frecuencia: "453.500 MHz", rx: "458.500 MHz", potencia: "30 W", accesorios: "Duplexor y gabinete", direccion: "Clínica Santa Fe, Santa Ana, azotea del edificio B", gps: "9.932900, -84.182600", clasificacion: "Alquilada por Radifax", checklist: "completo" },
    { serie: "SN-77003", frecuencia: "450.125 MHz", rx: "455.125 MHz", potencia: "40 W", accesorios: "Duplexor, antena colineal 6 dB", direccion: "Estación Central de Bomberos, San José, torre de comunicaciones", gps: "9.934100, -84.087700", clasificacion: "Alquilada por Radifax", normalizar: true },
];

const CONTACTOS = [
    { empresa: "Taller y Repuestos Alajuela", contacto: "Esteban Quesada", medio: "Teléfono", dato: "8845-1122", motivo: "Alquiler de seis radios portátiles para el personal del taller." },
    { empresa: "Constructora Pacífico", contacto: "Lucía Vargas", medio: "Correo", dato: "lvargas@constructorapacifico.example", motivo: "Cotización de una repetidora para una obra en Guanacaste." },
    { empresa: "Hotel Los Sueños", contacto: "Carolina Vega", medio: "Teléfono", dato: "2222-1111", motivo: "Ampliar el contrato con dos radios más (cliente con vendedor previo)." },
    { empresa: "Distribuidora Monteverde", contacto: "Andrés Mora", medio: "Correo", dato: "amora@monteverde.example", motivo: "Radios para la flotilla de reparto de la distribuidora." },
];

// Solicitudes de frecuencia: una por estado
const FRECUENCIAS = [
    { clave: "heredia-nueva", cliente: "Municipalidad de Heredia", serie: "SN-78001", frecuencia: "450.125 MHz", banda: "UHF", potencia: "40 W", zona: "Heredia, San Rafael y Santo Domingo", presentada: hace({ d: -20 }) },
    { clave: "heredia-vigente", cliente: "Municipalidad de Heredia", serie: "SN-78002", frecuencia: "460.250 MHz", banda: "UHF", potencia: "25 W", zona: "Casco central de Heredia", presentada: hace({ a: 1, m: 1 }), otorgada: hace({ a: 1 }), resolucion: "MICITT-DCNT-2025-0381" },
    { clave: "tamarindo-renovar", cliente: "Hacienda Tamarindo", serie: "SN-78003", frecuencia: "155.340 MHz", banda: "VHF", potencia: "35 W", zona: "Tamarindo, Santa Cruz y Nicoya", presentada: hace({ a: 5, d: 80 - 30 }), otorgada: hace({ a: 5, d: 80 }), resolucion: "MICITT-DCNT-2021-0147", renovacion: true },
    { clave: "atlas-urgente", cliente: "Seguridad Atlas S.A.", serie: "SN-78005", frecuencia: "453.800 MHz", banda: "UHF", potencia: "30 W", zona: "Gran Área Metropolitana", presentada: hace({ a: 5, d: 18 - 30 }), otorgada: hace({ a: 5, d: 18 }), resolucion: "MICITT-DCNT-2021-0092" },
    { clave: "clinica-vencida", cliente: "Clínica Santa Fe", serie: "SN-78004", frecuencia: "453.500 MHz", banda: "UHF", potencia: "30 W", zona: "Santa Ana y Escazú", presentada: hace({ a: 5, d: -70 }), otorgada: hace({ a: 5, d: -40 }), resolucion: "MICITT-DCNT-2021-0033" },
    { clave: "bomberos-cancelada", cliente: "Bomberos de Costa Rica", serie: "SN-77003", frecuencia: "151.725 MHz", banda: "VHF", potencia: "40 W", zona: "Región Central", presentada: hace({ d: -45 }), cancelar: "La institución desistió del trámite porque cambió de frecuencia de operación." },
];

// Boletas de servicio técnico: una por situación del flujo
const BOLETAS = [
    {
        clave: "preventivo-creada", cliente: "Seguridad Atlas S.A.", servicio: "Mantenimiento preventivo", contacto: "Roberto Alvarado", tel: "2290-1010", correo: "operaciones@seguridadatlas.example",
        equipos: [{ marca: "Kenwood", modelo: "TK-3170", serie: "SN-62003", tipo: "Portátil", acc: ["Antena", "Cargador"], problema: "Revisión periódica trimestral de los radios del turno diurno." }],
        hasta: "creada",
    },
    {
        clave: "reparacion-asignada", cliente: "Cooperativa de Taxis Escazú", servicio: "Reparación", contacto: "Mónica Salazar", tel: "2228-4040", correo: "gerencia@taxisescazu.example",
        equipos: [{ marca: "Motorola", modelo: "DGM4100", serie: "SN-64002", tipo: "Móvil", acc: ["Otros"], problema: "El radio no enciende al arrancar el vehículo; el fusible está bien." }],
        hasta: "asignada", tecnico: "ignacio",
    },
    {
        clave: "reparacion-proceso", cliente: "Cooperativa de Taxis Escazú", servicio: "Reparación", contacto: "Mónica Salazar", tel: "2228-4040", correo: "gerencia@taxisescazu.example",
        equipos: [{ marca: "Motorola", modelo: "DGM4100", serie: "SN-64003", tipo: "Móvil", acc: ["Antena"], problema: "Se escucha entrecortado y la pantalla se apaga sola." }],
        hasta: "proceso", tecnico: "ricardo", trabajo: { hallazgos: "Conector de antena flojo y oxidado.", detalles: "Se desarmó el equipo y se limpiaron los contactos.", etapa: "En diagnóstico" },
    },
    {
        clave: "reparado-cubierto", cliente: "Restaurante El Mirador", servicio: "Reparación", contacto: "Valeria Chinchilla", tel: "2441-5566", correo: "admin@elmirador.example",
        equipos: [{ marca: "Motorola", modelo: "CP200", serie: "SN-61002", tipo: "Portátil", acc: ["Cargador"], problema: "La batería no retiene carga y el botón PTT falla de forma intermitente." }],
        hasta: "cerrada", tecnico: "ricardo", resolucion: "Reparado", trabajo: { hallazgos: "Botón PTT desgastado.", acciones: "Se cambió el botón PTT y se probó en sitio.", detalles: "Cambio de botón y prueba de transmisión.", etapa: "Reparado" },
    },
    {
        clave: "no-reparado", cliente: "Seguridad Atlas S.A.", servicio: "Reparación", contacto: "Roberto Alvarado", tel: "2290-1010", correo: "operaciones@seguridadatlas.example",
        equipos: [{ marca: "Kenwood", modelo: "TK-3170", serie: "SN-62002", tipo: "Portátil", acc: ["Antena"], problema: "El equipo cayó al agua y no responde en ningún canal." }],
        hasta: "cerrada", tecnico: "ignacio", resolucion: "No reparado", trabajo: { hallazgos: "Placa principal con corrosión severa por humedad.", acciones: "Diagnóstico completo en banco de pruebas.", detalles: "Revisión de placa y pruebas de continuidad.", etapa: "En diagnóstico", justificacion: "La placa principal tiene corrosión que afecta varias capas; el costo de reparación supera el valor del equipo." },
    },
    {
        clave: "garantia", cliente: "Hacienda Tamarindo", servicio: "Reparación", contacto: "Ignacio Rojas", tel: "2653-7788", correo: "contacto@haciendatamarindo.example",
        equipos: [{ marca: "Kenwood", modelo: "TK-3401", serie: "SN-63002", tipo: "Portátil", acc: ["Batería", "Cargador"], problema: "El equipo apenas tiene un mes de uso y el audio salió distorsionado." }],
        hasta: "cerrada", tecnico: "ricardo", resolucion: "Garantía", trabajo: { hallazgos: "Falla de fábrica en el amplificador de audio.", acciones: "Se envió el equipo al proveedor para cambio por garantía.", detalles: "Pruebas de audio y diagnóstico.", etapa: "En diagnóstico", proveedor: "Kenwood Latinoamérica", caso: "KW-2026-0412" },
    },
    {
        clave: "repetidora-bitacora", cliente: "Municipalidad de Heredia", servicio: "Mantenimiento correctivo", contacto: "Ing. Rebeca Soto", tel: "2237-6000", correo: "radiocomunicaciones@heredia.example",
        equipos: [{ marca: "Motorola", modelo: "SLR 1000", serie: "SN-78001", tipo: "Repetidora", acc: ["Antena", "Otros"], problema: "Potencia de salida baja; se sospecha del cable coaxial o del duplexor." }],
        hasta: "cerrada", tecnico: "ricardo", resolucion: "Reparado", trabajo: { hallazgos: "Conector N del cable coaxial con humedad.", acciones: "Se reemplazó el conector y se selló con cinta autofundente.", detalles: "Medición de potencia antes y después del cambio.", etapa: "Reparado" },
    },
    {
        clave: "cancelada", cliente: "Clínica Santa Fe", servicio: "Mantenimiento preventivo", contacto: "Dra. Paula Jiménez", tel: "2282-3300", correo: "ti@clinicasantafe.example",
        equipos: [{ marca: "Kenwood", modelo: "TK-3170", serie: "SN-62005", tipo: "Portátil", acc: ["Cargador"], problema: "Revisión general solicitada por la administración de la clínica." }],
        hasta: "cancelada", motivo: "El cliente pospuso el mantenimiento hasta el próximo mes.",
    },
    // --- Escenarios que completan todos los estados y caminos del flujo de boletas ---
    {
        // Ya pasó por recepción física y nadie la ha tomado: aparece en las "disponibles" de los técnicos (el pool).
        clave: "recibida-disponible", cliente: "Seguridad Atlas S.A.", servicio: "Revisión diagnóstica", contacto: "Roberto Alvarado", tel: "2290-1010", correo: "operaciones@seguridadatlas.example",
        equipos: [{ marca: "Motorola", modelo: "CP200", serie: "SN-62001", tipo: "Portátil", acc: ["Antena"], problema: "El radio se reinicia solo cada vez que se presiona el botón de emergencia." }],
        hasta: "recibida", tecnico: "ricardo",
    },
    {
        // La asigna el coordinador (después de la recepción física) a un técnico concreto.
        clave: "asignada-por-coordinador", cliente: "Restaurante El Mirador", servicio: "Mantenimiento correctivo", contacto: "Valeria Chinchilla", tel: "2441-5566", correo: "admin@elmirador.example",
        equipos: [{ marca: "Motorola", modelo: "CP200", serie: "SN-61001", tipo: "Portátil", acc: ["Cargador"], problema: "Pierde alcance dentro del salón y se escucha con estática en el área de cocina." }],
        hasta: "asignada-coordinador", tecnico: "ignacio",
    },
    {
        clave: "reparacion-espera-repuesto", cliente: "Municipalidad de Heredia", servicio: "Reparación", contacto: "Ing. Rebeca Soto", tel: "2237-6000", correo: "radiocomunicaciones@heredia.example",
        equipos: [{ marca: "Motorola", modelo: "SLR 1000", serie: "SN-78002", tipo: "Repetidora", acc: ["Antena"], problema: "El duplexor presenta pérdidas y la repetidora transmite con baja potencia." }],
        hasta: "proceso", tecnico: "ricardo", trabajo: { hallazgos: "Duplexor dañado, no mantiene el aislamiento entre transmisión y recepción.", etapa: "En espera de repuesto", repuesto: "Duplexor UHF 450-470 MHz" },
    },
    {
        clave: "reparacion-en-curso-con-repuestos", cliente: "Cooperativa de Taxis Escazú", servicio: "Reparación", contacto: "Mónica Salazar", tel: "2228-4040", correo: "gerencia@taxisescazu.example",
        equipos: [{ marca: "Motorola", modelo: "DGM4100", serie: "SN-64005", tipo: "Móvil", acc: ["Antena"], problema: "El micrófono no transmite audio y la pantalla muestra un error al encender." }],
        hasta: "proceso", tecnico: "ignacio", usaRepuesto: true, trabajo: { hallazgos: "Micrófono de mano con cable interno cortado.", acciones: "Se reemplazó el micrófono y se probó la transmisión.", etapa: "En reparación" },
    },
    {
        // Reparación que no cubre ningún contrato: el técnico registra el cobro con su factura al cerrar.
        clave: "reparado-con-cobro", cliente: "Clínica Santa Fe", servicio: "Reparación", contacto: "Dra. Paula Jiménez", tel: "2282-3300", correo: "ti@clinicasantafe.example",
        equipos: [{ marca: "Motorola", modelo: "SLR 1000", serie: "SN-78004", tipo: "Repetidora", acc: ["Antena"], problema: "La repetidora no enciende después de una descarga eléctrica en la tormenta." }],
        hasta: "cerrada", tecnico: "ricardo", resolucion: "Reparado", cobro: { factura: "FAC-DEMO-0001", monto: 38500 },
        trabajo: { hallazgos: "Fuente de poder quemada por la descarga eléctrica.", acciones: "Se cambió la fuente de poder y se probó la repetidora.", detalles: "Cambio de fuente de poder y prueba completa de la repetidora.", etapa: "Reparado" },
    },
    {
        // Mantenimiento que el técnico cierra directamente, sin derivarlo a reparación.
        clave: "mantenimiento-cerrado", cliente: "Seguridad Atlas S.A.", servicio: "Mantenimiento preventivo", contacto: "Roberto Alvarado", tel: "2290-1010", correo: "operaciones@seguridadatlas.example",
        equipos: [{ marca: "Kenwood", modelo: "TK-3170", serie: "SN-62004", tipo: "Portátil", acc: ["Antena", "Cargador"], problema: "Mantenimiento preventivo semestral de los radios de la garita principal." }],
        hasta: "cerrada", tecnico: "ricardo", directo: true, trabajo: { detalles: "Limpieza de contactos, revisión de antena y prueba de alcance en sitio." },
    },
    {
        clave: "inactivada", cliente: "Hacienda Tamarindo", servicio: "Mantenimiento preventivo", contacto: "Pedro Alvarado", tel: "2653-2020", correo: "pedro@haciendatamarindo.example",
        equipos: [{ marca: "Kenwood", modelo: "TK-3401", serie: "SN-63001", tipo: "Portátil", acc: ["Antena"], problema: "Boleta registrada por error, el equipo corresponde a otro cliente." }],
        hasta: "inactivada", motivo: "Boleta duplicada: el equipo ya tenía otra boleta abierta.",
    },
];

// ---------- Etapas ----------
let equiposPorSerie = null;
async function equipos() {
    equiposPorSerie = Object.fromEntries((await llamar("admin", "GET", "/inventario/equipos")).map((e) => [e.numeroSerie, e]));
    return equiposPorSerie;
}

async function etapaInventario() {
    titulo("Inventario: equipos");
    await equipos();
    await resolverCatalogos();
    for (const e of EQUIPOS()) {
        await paso(`${e.serie} · ${e.marca} ${e.modelo}`, async () => {
            if (equiposPorSerie[e.serie]) return "omitido";
            await llamar("admin", "POST", "/inventario/equipos", {
                idCategoria: e.cat, marca: e.marca, modelo: e.modelo, descripcionTecnica: e.desc, numeroSerie: e.serie,
                idProveedor: PROVEEDOR[e.marca], propietario: "Radifax", ubicacion: "Bodega San José",
                fechaAdquisicion: "2026-02-10", costoCompra: e.costo,
            });
        });
    }
    await equipos();
}

async function etapaPlantillas() {
    titulo("Alquiler: plantillas de contrato");
    await resolverCatalogos();
    const existentes = await llamar("admin", "GET", "/contratos/plantillas");
    for (const p of PLANTILLAS) {
        await paso(`Plantilla «${p.nombre}»`, async () => {
            if (existentes.some((x) => x.nombre === p.nombre)) return "omitido";
            await llamar("admin", "POST", "/contratos/plantillas", {
                nombre: p.nombre, idCategoria: CATEGORIA[p.tipo], clausulas: p.clausulas, responsabilidades: p.responsabilidades,
                condicionesCancelacion: p.condicionesCancelacion, activa: true,
            });
        });
    }
}

async function etapaContratos() {
    await etapaPlantillas();
    titulo("Alquiler: contratos");
    await equipos();
    const catalogo = await llamar("vendedor", "GET", "/inventario/accesorios");
    const idAccesorio = (modelo, nombre) => catalogo.find((a) => a.modelo === modelo && a.nombre === nombre)?.id;
    const plantillas = await llamar("vendedor", "GET", "/contratos/plantillas");
    const idPlantilla = (nombre) => plantillas.find((p) => p.nombre === nombre)?.id;
    // Las fechas relativas a hoy (p. ej. «hace 11 meses») se mueven cada día: se acepta una diferencia de hasta 5 días.
    const cercana = (f, g) => Math.abs(new Date(String(f).slice(0, 10)) - new Date(g)) <= 5 * 86400000;
    const buscar = async (c) => (await llamar("vendedor", "GET", "/alquiler/contratos")).find((x) => x.empresa === c.empresa && cercana(x.fechaInicio, c.inicio));
    const hoyIso = iso(hoy);

    for (const c of CONTRATOS) {
        let existente = await buscar(c);
        await paso(`Contrato de ${c.empresa}${c.borrador ? " (borrador)" : ""}`, async () => {
            if (existente) return "omitido";
            const accesorios = c.accesorios.map(([m, n, cant]) => ({ idAccesorioModelo: idAccesorio(m, n), cantidad: cant }));
            if (accesorios.some((a) => !a.idAccesorioModelo)) throw new Error("No se encontró un accesorio del catálogo");
            if (!idPlantilla(c.plantilla)) throw new Error(`No existe la plantilla ${c.plantilla}`);
            const modelo = PLANTILLAS.find((p) => p.nombre === c.plantilla);
            const r = await llamar("vendedor", "POST", "/alquiler/contratos", {
                empresa: c.empresa, contacto: c.contacto, telefono: c.telefono, correo: c.correo, direccion: c.direccion,
                responsabilidades: modelo.responsabilidades, penalizacion: modelo.condicionesCancelacion,
                idPlantilla: idPlantilla(c.plantilla), fechaInicio: c.inicio, fechaVencimiento: c.vence, montoMensual: c.monto,
                moneda: c.moneda ?? "CRC", condiciones: c.condiciones, cubreReparaciones: c.cubre, montoCobertura: c.cubre ? Math.round(c.monto * 0.1) : null, series: c.series, accesorios,
            });
            existente = r.contrato;
        });
        existente = existente ?? await buscar(c);
        if (!existente) continue;

        // El contrato nace en borrador: se activa con su documento firmado (salvo el que se deja para probar la firma).
        if (!c.borrador) {
            await paso(`Activar el contrato de ${c.empresa} con el documento firmado`, async () => {
                const det = await llamar("vendedor", "GET", `/alquiler/contratos/${existente.idContrato}`);
                if (det.contrato.estadoRegistrado !== "Borrador") return "omitido";
                const inicioPasado = c.inicio < hoyIso;
                await llamar("vendedor", "POST", `/alquiler/contratos/${existente.idContrato}/activar`,
                    formularioActivacion(c.empresa, inicioPasado ? c.inicio : hoyIso, inicioPasado ? c.inicio : ""));
            });
        }

        if (c.renovar) {
            await paso(`Renovar el contrato de ${c.empresa}`, async () => {
                const det = await llamar("vendedor", "GET", `/alquiler/contratos/${existente.idContrato}`);
                if (det.contrato.estadoRegistrado === "Renovado" || det.contrato.idContratoSucesor) return "omitido";
                const nuevo = await llamar("vendedor", "POST", `/alquiler/contratos/${existente.idContrato}/renovar`, c.renovar);
                await llamar("vendedor", "POST", `/alquiler/contratos/${nuevo.contrato.idContrato}/activar`, formularioActivacion(`Renovación ${c.empresa}`, hoyIso, ""));
            });
        }
        if (c.cancelar) {
            await paso(`Cancelar el contrato de ${c.empresa}`, async () => {
                const det = await llamar("vendedor", "GET", `/alquiler/contratos/${existente.idContrato}`);
                if (det.contrato.estadoRegistrado === "Cancelado") return "omitido";
                await llamar("vendedor", "POST", `/alquiler/contratos/${existente.idContrato}/cancelar`, { ...c.cancelar, fechaCancelacion: hoyIso });
            });
        }
    }
    await equipos();
}

async function etapaBaterias() {
    titulo("Alquiler: baterías de los radios");
    await equipos();
    for (const b of BATERIAS) {
        await paso(`${b.serie} · batería cambiada el ${b.fecha}`, async () => {
            const eq = equiposPorSerie[b.serie];
            if (!eq) throw new Error("El equipo no existe");
            const historial = await llamar("admin", "GET", `/alquiler/radios/${eq.idEquipo}/baterias`);
            if (historial.length > 0) return "omitido";
            await llamar("admin", "POST", "/alquiler/radios/bateria", { idEquipo: eq.idEquipo, numeroSerieBateria: b.batería, fechaCambio: b.fecha });
        });
    }
}

async function etapaRepetidoras() {
    titulo("Alquiler: repetidoras (ficha, checklist y documentos)");
    const requisitos = (await llamar("admin", "GET", "/alquiler/repetidoras/SN-77003/checklist")).requisitos.map((r) => r.idRequisito);
    for (const f of FICHAS) {
        const datos = {
            numeroSerie: f.serie, modelo: "SLR 1000", frecuencia: f.frecuencia, frecuenciaRecepcion: f.rx, potencia: f.potencia,
            accesorios: f.accesorios, direccionInstalacion: f.direccion, coordenadasGPS: f.gps, clasificacion: f.clasificacion,
        };
        await paso(`${f.serie} · ficha técnica`, async () => {
            const rep = (await llamar("admin", "GET", "/alquiler/repetidoras")).find((r) => r.numeroSerie === f.serie);
            if (!rep) throw new Error("La repetidora no está en un contrato de alquiler");
            if (rep.tieneFicha) {
                if (!f.normalizar || rep.accesorios === f.accesorios) return "omitido";
                await llamar("admin", "PUT", "/alquiler/repetidoras/ficha", datos);
                return;
            }
            await llamar("admin", "POST", "/alquiler/repetidoras/ficha", datos);
        });
        if (f.checklist) {
            await paso(`${f.serie} · checklist ${f.checklist}`, async () => {
                const actual = await llamar("admin", "GET", `/alquiler/repetidoras/${f.serie}/checklist`);
                if (actual.repetidora.estadoChecklist !== "Sin checklist") return "omitido";
                const cumplidos = f.checklist === "completo" ? requisitos : requisitos.slice(0, requisitos.length - 2);
                await llamar("admin", "POST", `/alquiler/repetidoras/${f.serie}/checklist`, {
                    cumplidos,
                    observaciones: f.checklist === "completo" ? "Todos los requisitos verificados en sitio." : "Falta confirmar la frecuencia autorizada y la prueba en taller.",
                });
            });
        }
        if (f.docs) {
            await paso(`${f.serie} · documentos técnicos`, async () => {
                const existentes = await llamar("admin", "GET", `/alquiler/repetidoras/${f.serie}/documentos`);
                if (existentes.length > 0) return "omitido";
                const subir = async (buffer, nombre, tipoArchivo, tipoDocumento, nombreDocumento) => {
                    const form = new FormData();
                    form.append("Archivo", archivo(buffer, nombre, tipoArchivo));
                    form.append("TipoDocumento", tipoDocumento);
                    form.append("NombreDocumento", nombreDocumento);
                    await llamar("admin", "POST", `/alquiler/repetidoras/${f.serie}/documentos`, form);
                };
                await subir(PDF("Plano de instalacion - Cerro Tures"), "plano-instalacion.pdf", "application/pdf", "Plano", "Plano de instalación");
                await subir(PNG, "acta-instalacion.png", "image/png", "Acta de instalación", "Acta de instalación firmada");
            });
        }
    }
}

async function etapaContactos() {
    titulo("Alquiler: contactos iniciales (recepcionista)");
    for (const c of CONTACTOS) {
        await paso(`${c.empresa} · ${c.contacto}`, async () => {
            const lista = await llamar("recepcion", "GET", "/alquiler/contactos");
            if (lista.some((x) => x.empresa === c.empresa && x.contacto === c.contacto)) return "omitido";
            await llamar("recepcion", "POST", "/alquiler/contactos", {
                empresa: c.empresa, contacto: c.contacto, medioContacto: c.medio, datoContacto: c.dato, motivo: c.motivo, confirmarDuplicado: true,
            });
        });
    }
}

async function etapaFrecuencias() {
    titulo("Frecuencias de radio");
    const clientes = await llamar("admin", "GET", "/frecuencias/clientes");
    const ids = {};
    for (const f of FRECUENCIAS) {
        const cliente = clientes.find((c) => c.empresa === f.cliente);
        await paso(`${f.cliente} · ${f.serie} · ${f.frecuencia}`, async () => {
            if (!cliente) throw new Error("El cliente no existe");
            const lista = await llamar("admin", "GET", "/frecuencias/solicitudes");
            const previa = lista.find((s) => s.empresa === f.cliente && s.numeroSerie === f.serie && s.frecuencia === f.frecuencia && !s.idSolicitudOrigen);
            if (previa) { ids[f.clave] = previa.idSolicitud; return "omitido"; }
            const repetidoras = await llamar("admin", "GET", `/frecuencias/clientes/${cliente.idCliente}/repetidoras`);
            const rep = repetidoras.find((r) => r.numeroSerie === f.serie);
            if (!rep) throw new Error("La repetidora no está asociada a un contrato de este cliente");
            const form = new FormData();
            form.append("IdCliente", String(cliente.idCliente));
            form.append("IdEquipo", String(rep.idEquipo));
            form.append("Frecuencia", f.frecuencia);
            form.append("Banda", f.banda);
            form.append("Potencia", f.potencia);
            form.append("ZonaCobertura", f.zona);
            form.append("FechaPresentacion", f.presentada);
            form.append("Formularios", archivo(PDF("Formulario de solicitud de frecuencia"), "formulario-solicitud.pdf", "application/pdf"));
            form.append("Acuses", archivo(PDF("Acuse de recibo del tramite"), "acuse-recibo.pdf", "application/pdf"));
            const r = await llamar("vendedor", "POST", "/frecuencias/solicitudes", form);
            ids[f.clave] = r.idSolicitud ?? r.solicitud?.idSolicitud;
        });
        const id = ids[f.clave];
        if (!id) continue;
        if (f.otorgada) {
            await paso(`  otorgamiento de ${f.clave}`, async () => {
                const s = await llamar("admin", "GET", `/frecuencias/solicitudes/${id}`);
                if (s.estado !== "En solicitud") return "omitido";
                await llamar("vendedor", "POST", `/frecuencias/solicitudes/${id}/otorgamiento`, { fechaOtorgamiento: f.otorgada, numeroResolucion: f.resolucion });
            });
        }
        if (f.cancelar) {
            await paso(`  cancelación de ${f.clave}`, async () => {
                const s = await llamar("admin", "GET", `/frecuencias/solicitudes/${id}`);
                if (s.estado === "Cancelada") return "omitido";
                await llamar("vendedor", "POST", `/frecuencias/solicitudes/${id}/cancelacion`, { motivo: f.cancelar });
            });
        }
    }
    // Renovación en curso de la frecuencia de Hacienda Tamarindo
    const origen = ids["tamarindo-renovar"];
    if (origen) {
        await paso("Renovación de la frecuencia de Hacienda Tamarindo", async () => {
            const lista = await llamar("admin", "GET", "/frecuencias/solicitudes");
            if (lista.some((s) => s.idSolicitudOrigen === origen)) return "omitido";
            const o = await llamar("admin", "GET", `/frecuencias/solicitudes/${origen}`);
            const form = new FormData();
            form.append("IdCliente", String(o.idCliente));
            form.append("IdEquipo", String(o.idEquipo));
            form.append("IdSolicitudOrigen", String(origen));
            form.append("Frecuencia", o.frecuencia);
            form.append("Banda", o.banda);
            form.append("Potencia", o.potencia);
            form.append("ZonaCobertura", o.zonaCobertura);
            form.append("FechaPresentacion", dias(-5));
            form.append("Formularios", archivo(PDF("Formulario de renovacion"), "formulario-renovacion.pdf", "application/pdf"));
            form.append("Acuses", archivo(PDF("Acuse de recibo de la renovacion"), "acuse-renovacion.pdf", "application/pdf"));
            await llamar("vendedor", "POST", "/frecuencias/solicitudes", form);
        });
    }
    await paso("Generar las alertas de vencimiento", async () => {
        await llamar("admin", "POST", "/frecuencias/alertas/verificar");
    });
}

async function etapaTickets() {
    titulo("Tickets de servicio técnico");
    const clientesTickets = await llamar("recepcion", "GET", "/tickets/clientes");
    const tecnicos = await llamar("admin", "GET", "/tickets/tecnicos");
    const idTecnico = { ricardo: tecnicos.find((t) => sinTildes(t.nombre).startsWith("ricardo"))?.idUsuario, ignacio: tecnicos.find((t) => sinTildes(t.nombre).startsWith("ignacio"))?.idUsuario };
    if (!idTecnico.ricardo || !idTecnico.ignacio) throw new Error("Faltan los técnicos Ricardo Infante o Ignacio López; ejecute Reiniciar-Datos.cjs (o Sincronizar-BD.cjs) para crearlos.");
    const rolPorId = { [idTecnico.ricardo]: "ricardo", [idTecnico.ignacio]: "ignacio" };

    await paso("Especialidades de los técnicos", async () => {
        if (tecnicos.every((t) => t.especialidades.length > 0)) return "omitido";
        await llamar("admin", "PUT", `/tickets/tecnicos/${idTecnico.ricardo}/especialidades`, { especialidades: ["Radios", "Repetidoras"] });
        await llamar("admin", "PUT", `/tickets/tecnicos/${idTecnico.ignacio}/especialidades`, { especialidades: ["Radios"] });
    });

    const ver = (id) => llamar("admin", "GET", `/tickets/${id}`);
    const version = async (id) => (await ver(id)).version;

    for (const b of BOLETAS) {
        await paso(`Boleta ${b.clave} · ${b.cliente}`, async () => {
            let hizoAlgo = false;
            const serie = b.equipos[0].serie;
            const previas = await llamar("admin", "GET", `/tickets?Pagina=1&TamanoPagina=20&IncluirInactivos=true&Texto=${encodeURIComponent(serie)}`);
            let t;
            if ((previas.items ?? []).length > 0) {
                t = await ver(previas.items[0].idTicket);
            } else {
                const cliente = clientesTickets.find((c) => c.empresa === b.cliente);
                t = await llamar("recepcion", "POST", "/tickets", {
                    solicitud: crypto.randomUUID(), idCliente: cliente?.idCliente, empresa: b.cliente, contacto: b.contacto, telefono: b.tel,
                    correo: b.correo, tipoServicio: b.servicio, confirmarAlquilerOtroCliente: true,
                    equipos: b.equipos.map((e) => ({
                        marca: e.marca, modelo: e.modelo, tipo: e.tipo, especialidad: e.tipo === "Repetidora" ? "Repetidoras" : "Radios",
                        numeroSerie: e.serie, accesorios: e.acc, problema: e.problema,
                    })),
                });
                t = await ver(t.idTicket);
                hizoAlgo = true;
            }
            const id = t.idTicket;
            if (["Cerrada", "Cancelada"].includes(t.estado)) return hizoAlgo ? undefined : "omitido";

            if (b.hasta === "cancelada") {
                await llamar("recepcion", "POST", `/tickets/${id}/cancelar`, { version: t.version, motivo: b.motivo });
                return;
            }
            if (b.hasta === "creada") return hizoAlgo ? undefined : "omitido";

            if (b.hasta === "inactivada") {
                await llamar("admin", "POST", `/tickets/${id}/inactivar`, { version: t.version, motivo: b.motivo });
                return;
            }

            // Recepción física (la confirma un técnico) antes de que la boleta pueda tomarse o asignarse.
            const confirmarRecepcion = async () => {
                if (t.fechaRecepcionFisica || t.idGiraOrigen) return;
                await llamar(b.tecnico, "POST", `/tickets/${id}/recepcion-fisica`, { version: t.version });
                hizoAlgo = true;
                t = await ver(id);
            };
            if (b.hasta === "recibida") {
                await confirmarRecepcion();
                return hizoAlgo ? undefined : "omitido";
            }
            if (b.hasta === "asignada-coordinador") {
                await confirmarRecepcion();
                if (!t.idTecnicoAsignado) {
                    await llamar("coordinador", "POST", `/tickets/${id}/asignacion`, { version: t.version, idTecnico: idTecnico[b.tecnico], confirmarSobrecarga: true });
                    hizoAlgo = true;
                }
                return hizoAlgo ? undefined : "omitido";
            }

            // Los técnicos toman las boletas disponibles (el sistema ya no las asigna solo).
            if (!t.idTecnicoAsignado) {
                await confirmarRecepcion();
                await llamar(b.tecnico, "POST", `/tickets/${id}/tomar`, { version: t.version });
                hizoAlgo = true;
                t = await ver(id);
            }
            const tecnico = rolPorId[t.idTecnicoAsignado];
            if (!tecnico) throw new Error("La boleta quedó asignada a un técnico que el cargador no conoce");
            if (b.hasta === "asignada") return hizoAlgo ? undefined : "omitido";

            if (!t.fechaRecepcionFisica) {
                await llamar(tecnico, "POST", `/tickets/${id}/recepcion-fisica`, { version: t.version });
                hizoAlgo = true;
                t = await ver(id);
            }
            if (t.estado === "Asignada") {
                await llamar(tecnico, "POST", `/tickets/${id}/iniciar`, { version: t.version });
                hizoAlgo = true;
                t = await ver(id);
            }

            const trabajo = (extra = {}) => ({
                servicioRealizado: b.directo ? "Mantenimiento estándar" : b.servicio, detallesTrabajo: b.trabajo?.detalles ?? "Revisión y pruebas del equipo.", observaciones: null,
                hallazgos: b.trabajo?.hallazgos ?? null, acciones: b.trabajo?.acciones ?? null, etapa: b.trabajo?.etapa ?? "En diagnóstico",
                repuesto: b.trabajo?.repuesto ?? null, resolucion: null, tieneCobro: !!b.cobro, numeroFactura: b.cobro?.factura ?? null, monto: b.cobro?.monto ?? null,
                justificacionTecnica: b.trabajo?.justificacion ?? null, proveedor: b.trabajo?.proveedor ?? null, casoProveedor: b.trabajo?.caso ?? null, ...extra,
            });
            if (b.hasta === "proceso") {
                if (!t.trabajo?.hallazgos) {
                    await llamar(tecnico, "PUT", `/tickets/${id}/trabajo`, { version: t.version, trabajo: trabajo() });
                    hizoAlgo = true;
                }
                if (b.usaRepuesto) {
                    const usados = await llamar(tecnico, "GET", `/tickets/${id}/repuestos`);
                    if (!(usados ?? []).length) {
                        const disponibles = await llamar(tecnico, "GET", "/tickets/repuestos");
                        const r = (disponibles ?? []).find((x) => x.cantidad > 0);
                        if (r) {
                            await llamar(tecnico, "POST", `/tickets/${id}/repuestos`, { idRepuesto: r.id, cantidad: 1 });
                            hizoAlgo = true;
                        }
                    }
                }
                return hizoAlgo ? undefined : "omitido";
            }

            // Mantenimiento: el técnico lo deriva a reparación antes de cerrarlo con una resolución
            if (b.servicio !== "Reparación" && !t.esReparacion && !b.directo) {
                await llamar(tecnico, "POST", `/tickets/${id}/derivar-reparacion`, { version: t.version });
                t = await ver(id);
                const nueva = (await llamar("admin", "GET", `/tickets?Pagina=1&TamanoPagina=20&IncluirInactivos=true&Texto=${encodeURIComponent(serie)}`)).items;
                t = await ver(nueva.find((x) => x.estado !== "Cerrada")?.idTicket ?? id);
                // La reparación derivada vuelve a las boletas disponibles: el técnico la toma otra vez.
                if (!t.idTecnicoAsignado) {
                    if (!t.fechaRecepcionFisica && !t.idGiraOrigen) {
                        await llamar(tecnico, "POST", `/tickets/${t.idTicket}/recepcion-fisica`, { version: t.version });
                        t = await ver(t.idTicket);
                    }
                    await llamar(tecnico, "POST", `/tickets/${t.idTicket}/tomar`, { version: t.version });
                    t = await ver(t.idTicket);
                }
            }
            await llamar(tecnico, "POST", `/tickets/${t.idTicket}/cerrar`, {
                version: t.version,
                trabajo: trabajo({ resolucion: b.resolucion, etapa: b.resolucion === "Reparado" ? "Reparado" : b.trabajo?.etapa ?? "En diagnóstico" }),
            });
        });
    }
}

async function etapaStock() {
    titulo("Inventario: stock mínimo y movimientos");
    await equipos();
    const categorias = await llamar("admin", "GET", "/inventario/stock/categorias");
    const minimos = { "Radio móvil": 2, "Repetidora": 1, "Radio portátil": 5 };
    for (const [nombre, minimo] of Object.entries(minimos)) {
        await paso(`Stock mínimo de ${nombre}: ${minimo}`, async () => {
            const c = categorias.find((x) => sinTildes(x.categoria) === sinTildes(nombre));
            if (!c) throw new Error("La categoría no existe");
            if (c.cantidadMinima === minimo) return "omitido";
            await llamar("admin", "PUT", `/inventario/stock/categorias/${c.idCategoria}/minimo`, { cantidadMinima: minimo });
        });
    }
    const antena = equiposPorSerie["LT-ANT-01"];
    if (antena) {
        const marcadoEn = async (marca) => (await llamar("admin", "GET", `/inventario/movimientos?idEquipo=${antena.idEquipo}`)).some((m) => (m.observacion ?? "").includes(marca));
        await paso("Entrada de 10 antenas (compra)", async () => {
            if (await marcadoEn("[demo-compra]")) return "omitido";
            await llamar("admin", "POST", "/inventario/movimientos/entrada", { idEquipo: antena.idEquipo, tipoMovimiento: "Compra", cantidad: 10, observacion: "Compra a Distribuidora Tecnológica CR [demo-compra]" });
        });
        await paso("Salida de 1 antena (pérdida)", async () => {
            if (await marcadoEn("[demo-perdida]")) return "omitido";
            await llamar("admin", "POST", "/inventario/movimientos/salida", { idEquipo: antena.idEquipo, tipoMovimiento: "Pérdida", cantidad: 1, observacion: "Antena extraviada durante una visita técnica [demo-perdida]" });
        });
    }
    // Un equipo dado de baja con motivo y otro en mantenimiento, para mostrar los demás estados
    const baja = equiposPorSerie["SN-61006"];
    await paso("SN-61006 · dado de baja con motivo", async () => {
        const eq = (await equipos())["SN-61006"];
        if (!eq || eq.estado === "Dado de baja") return "omitido";
        if (eq.estado !== "Disponible") return "omitido";
        await llamar("admin", "PATCH", `/inventario/equipos/${eq.idEquipo}/estado`, { estado: "Dado de baja", motivo: "Daño irreparable en la carcasa y la placa por una caída." });
    });
    void baja;
}


// ---------- Registros extra para la demostración ----------
// Lo que la demostración del Sprint 3 necesita y no sale de las demás etapas: una segunda vendedora activa (para reasignar
// responsables), un prospecto que coincide con un cliente existente (para probar que se vincula en lugar de duplicar)
// y los archivos de ejemplo (un PDF válido y una imagen que debe rechazarse) en la carpeta Demo.
async function etapaDemo() {
    titulo("Demostración: registros extra");
        // Responsable del prospecto: Kimberly (cuenta de prueba). Se busca por correo porque los ids cambian al reiniciar la base.
    const cuentasVend = await llamar("admin", "GET", "/cuentas?texto=kimberly&pagina=1&tamanoPagina=5");
    const idKimberly = (cuentasVend.items ?? []).find((c) => c.correo === CUENTAS.vendedor[0])?.idUsuario;
    if (!idKimberly) throw new Error("No se encontró la cuenta de Kimberly Sánchez.");
    await paso("Prospecto Hotel Los Sueños Jacó (coincide con el cliente Hotel Los Sueños)", async () => {
        const lista = await llamar("vendedor", "GET", "/crm/prospectos");
        const filas = Array.isArray(lista) ? lista : lista?.items ?? lista?.datos ?? [];
        if (filas.some((p) => p.empresa === "Hotel Los Sueños Jacó")) return "omitido";
        await llamar("vendedor", "POST", "/crm/prospectos", {
            empresa: "Hotel Los Sueños Jacó", sector: "Turismo y hotelería", idVendedor: idKimberly, direccion: "Jacó, Puntarenas", telefono: "26300000", correo: "compras@lossuenos.example",
            contacto: "Carolina Vega", tamanoFlota: 6, fuente: "Referido", confirmarDuplicado: true, justificacionDuplicado: "Sucursal nueva del mismo grupo hotelero.",
        });
    });
    // Cotizaciones de ejemplo (de Jared): una enviada y otra en negociación, para ver la lista y los cambios de estado.
    const modelos = await llamar("vendedor", "GET", "/inventario/modelos").catch(() => []);
    const modelo = (nombre) => (Array.isArray(modelos) ? modelos : []).find((m) => sinTildes(m.nombre ?? m.modelo ?? "").includes(sinTildes(nombre)));
    for (const [empresa, estados, lineas, quien] of [
        ["Hotel Costa Esmeralda", ["Enviada"], [["CP200", 6, 150000], ["TK-3170", 2, 138000]], "vendedor"],
        ["Constructora Meridiano", ["Enviada", "En negociación"], [["DGM4100", 4, 310000]], "henry"],
    ]) {
        await paso(`Cotización de ${empresa}`, async () => {
            const lista = await llamar(quien, "GET", "/crm/prospectos");
            const filas = Array.isArray(lista) ? lista : lista?.items ?? lista?.datos ?? [];
            const p = filas.find((x) => x.empresa === empresa);
            if (!p) throw new Error("No existe el prospecto");
            const existentes = await llamar(quien, "GET", "/cotizaciones");
            if ((Array.isArray(existentes) ? existentes : existentes?.items ?? []).some((c) => c.idProspecto === p.idProspecto)) return "omitido";
            const productos = lineas.map(([nombre, cantidad, precio]) => {
                const m = modelo(nombre);
                if (!m) throw new Error("No se encontró el modelo " + nombre);
                return { idProducto: m.idModelo, descripcion: `${m.marca ?? ""} ${m.nombre ?? m.modelo ?? nombre}`.trim(), cantidad, precioUnitario: precio };
            });
            const c = await llamar(quien, "POST", "/cotizaciones", { idProspecto: p.idProspecto, fecha: iso(hoy), lineas: productos });
            const id = c.idCotizacion ?? c.cotizacion?.idCotizacion;
            for (const estado of estados) await llamar(quien, "PATCH", `/cotizaciones/${id}/estado`, { estado });
        });
    }
    await paso("Archivos de ejemplo en la carpeta Demo (contrato-firmado.pdf y foto-no-pdf.png)", async () => {
        const carpeta = require("path").join(__dirname, "Demo");
        require("fs").mkdirSync(carpeta, { recursive: true });
        require("fs").writeFileSync(require("path").join(carpeta, "contrato-firmado.pdf"), PDF("Contrato firmado de demostracion - Radifax S.A."));
        require("fs").writeFileSync(require("path").join(carpeta, "foto-no-pdf.png"), PNG);
    });
}


// ---------- Giras ----------
// Nombres de las giras de ejemplo; Preparar-Demo reparte las ya cerradas en los últimos meses para que el panel tenga historia.
const GIRAS_DEMO = [
    { nombre: "Mantenimiento zona norte", tipo: "Programada", tecnico: "ricardo", clientes: [0, 1, 2], estado: "Cerrada", cerrarBoletas: true },
    { nombre: "Revisión de repetidoras Guanacaste", tipo: "Programada", tecnico: "ignacio", clientes: [3, 4], estado: "Cerrada", cerrarBoletas: true },
    { nombre: "Visita preventiva San José centro", tipo: "Programada", tecnico: "ricardo", clientes: [5, 6, 7], estado: "Cerrada", cerrarBoletas: true },
    { nombre: "Visita correctiva Heredia", tipo: "Programada", tecnico: "ignacio", clientes: [1], estado: "Cerrada", cerrarBoletas: true },
    { nombre: "Revisión de radios zona sur", tipo: "Programada", tecnico: "ignacio", clientes: [8, 9], estado: "Cerrada" },
    { nombre: "Mantenimiento zona Caribe", tipo: "Programada", tecnico: "ricardo", clientes: [2, 3], estado: "En curso" },
    { nombre: "Entrega de equipos en Alajuela", tipo: "Programada", tecnico: "ignacio", clientes: [4, 6], estado: "Planificada" },
    { nombre: "Instalación de repetidora Cerro Buenavista", tipo: "Instalacion", tecnico: "ricardo", clientes: [2], estado: "Planificada",
      sitio: { nombre: "Cerro Buenavista", latitud: 9.7386, longitud: -83.7569, propiedadRadifax: true, resultadoCobertura: "Favorable", referenciaAnalisis: "Estudio de cobertura DEMO-001" } },
    { nombre: "Visita cancelada por lluvias", tipo: "Programada", tecnico: "ignacio", clientes: [5], estado: "Cancelada", motivo: "Se canceló por lluvias fuertes y deslizamientos en la ruta." },
];
// El técnico atiende y cierra la boleta de mantenimiento de un equipo de la gira (como en «Trabajo y cierre»): así la gira cerrada
// tiene boletas cerradas y su resumen ejecutivo (GGPR-009) puede generarse con datos reales al cerrarla.
async function cerrarBoletaDeGira(quien, idTicket) {
    const ver = () => llamar(quien, "GET", `/tickets/${idTicket}`);
    let t = await ver();
    if (t.estado === "Cerrada") return;
    // Las reparaciones y revisiones diagnósticas se quedan en el taller: la gira se cierra con ese motivo y no se cierran aquí.
    if (["Reparación", "Revisión diagnóstica"].includes(t.tipoServicio ?? t.tipo)) return;
    if (t.estado === "Asignada") {
        if (!t.fechaRecepcionFisica) {
            await llamar(quien, "POST", `/tickets/${idTicket}/recepcion-fisica`, { version: t.version });
            t = await ver();
        }
        await llamar(quien, "POST", `/tickets/${idTicket}/iniciar`, { version: t.version });
        t = await ver();
    }
    await llamar(quien, "POST", `/tickets/${idTicket}/cerrar`, {
        version: t.version,
        trabajo: {
            servicioRealizado: "Mantenimiento estándar", detallesTrabajo: "Limpieza, revisión de antena y pruebas de transmisión y recepción en sitio.", observaciones: null,
            hallazgos: "Equipo en buen estado, con polvo en los contactos.", acciones: "Limpieza general y prueba de alcance.", etapa: "En diagnóstico",
            repuesto: null, resolucion: null, tieneCobro: false, numeroFactura: null, monto: null, justificacionTecnica: null, proveedor: null, casoProveedor: null,
        },
    });
}

async function etapaGiras() {
    titulo("Giras");
    const tecnicos = await llamar("coordinador", "GET", "/giras/tecnicos");
    const clientes = await llamar("coordinador", "GET", "/giras/clientes");
    const idDe = (clave) => { const t = tecnicos.find((x) => sinTildes(x.nombre).startsWith(clave)); if (!t) throw new Error("No se encontró el técnico " + clave); return t.idUsuario ?? t.id; };
    // Una gira por vehículo y por día: se registran tantos vehículos como giras de ejemplo.
    let vehiculos = await llamar("coordinador", "GET", "/giras/vehiculos");
    for (let i = vehiculos.length; i < GIRAS_DEMO.length; i++) {
        await paso(`Vehículo SJB-${4521 + i}`, () => llamar("coordinador", "POST", "/giras/vehiculos", { placa: `SJB-${4521 + i}`, descripcion: i === 0 ? "Pick-up del taller" : `Vehículo de servicio ${i + 1}` }));
    }
    vehiculos = await llamar("coordinador", "GET", "/giras/vehiculos");
    const idDeVehiculo = (i) => vehiculos[i % vehiculos.length]?.id ?? vehiculos[i % vehiculos.length]?.idVehiculo;
    const existentes = await llamar("coordinador", "GET", "/giras?historial=true").catch(() => []);
    const hoyTxt = iso(hoy);
    let hora = 7;
    for (const [pos, g] of GIRAS_DEMO.entries()) {
        await paso(`Gira ${g.nombre} (${g.estado})`, async () => {
            if (Array.isArray(existentes) && existentes.some((x) => x.nombre === g.nombre)) return "omitido";
            hora += 1;
            const idTec = idDe(g.tecnico);
            const creada = await llamar("coordinador", "POST", "/giras", { nombre: g.nombre, tipo: g.tipo, fechaInicio: `${hoyTxt}T${String(hora).padStart(2, "0")}:00:00`, objetivo: "Visita de mantenimiento y revisión de los equipos del cliente.", idVehiculo: idDeVehiculo(pos), tecnicos: [idTec], confirmarTecnicosOcupados: true, ...(g.sitio ? { sitioInstalacion: g.sitio } : {}) });
            const id = creada?.idGira ?? creada?.id ?? creada;
            for (const i of g.clientes) {
                const c = clientes[i % clientes.length];
                await llamar("coordinador", "POST", `/giras/${id}/clientes`, { idCliente: c.idCliente ?? c.id, idTecnico: idTec, minutosEstimados: 45 });
            }
            if (g.estado === "Cancelada") {
                await llamar("admin", "DELETE", `/giras/${id}`, { motivo: g.motivo });
                return;
            }
            if (g.estado === "Planificada") return;
            const paradas = await llamar("coordinador", "GET", `/giras/${id}/paradas`);
            await llamar(g.tecnico, "POST", `/giras/${id}/operaciones-tecnico`, { operacion: "Iniciar" });
            const visitar = g.estado === "Cerrada" ? paradas : paradas.slice(0, 1);
            for (const p of visitar) await llamar(g.tecnico, "POST", `/giras/${id}/operaciones-tecnico`, { operacion: "Llegada", idGiraCliente: p.idGiraCliente });
            if (g.cerrarBoletas) {
                for (const p of paradas) for (const eq of p.equipos) {
                    const quien = ["ricardo", "ignacio"].find((k) => idDe(k) === eq.idTecnicoAsignado);
                    const idTicket = eq.idTicket ?? eq.idTicketExistente;
                    if (quien && idTicket) await cerrarBoletaDeGira(quien, idTicket);
                }
            }
            if (g.estado === "Cerrada") {
                await llamar(g.tecnico, "POST", `/giras/${id}/operaciones-tecnico`, { operacion: "Regreso" });
                await llamar("coordinador", "POST", `/giras/${id}/cerrar`, { confirmarBoletasPendientes: true, motivoBoletasAbiertas: "Equipos quedan en taller para reparación; se entregan en la próxima visita.", confirmarRegresosPendientes: true, observaciones: "Sin novedades" });
            }
        });
    }
}

// Giras express: se crean con lo mínimo (cliente, técnico y motivo) y luego se formalizan. Una queda pendiente y otra formalizada.
async function etapaGirasExpress() {
    titulo("Giras express");
    const clientes = await llamar("coordinador", "GET", "/giras/clientes");
    const tecnicos = await llamar("coordinador", "GET", "/giras/tecnicos");
    await paso("Vehículo de atención urgente SJB-9001", async () => {
        const actuales = await llamar("coordinador", "GET", "/giras/vehiculos");
        if (actuales.some((v) => v.placa === "SJB-9001")) return "omitido";
        await llamar("coordinador", "POST", "/giras/vehiculos", { placa: "SJB-9001", descripcion: "Vehículo de atención urgente" });
    });
    const vehiculos = (await llamar("coordinador", "GET", "/giras/vehiculos")).filter((v) => v.placa === "SJB-9001");
    const idDe = (clave) => { const t = tecnicos.find((x) => sinTildes(x.nombre).startsWith(clave)); if (!t) throw new Error("No se encontró el técnico " + clave); return t.idUsuario ?? t.id; };
    const existentes = await llamar("coordinador", "GET", "/giras?historial=true").catch(() => []);
    const yaHayExpress = (Array.isArray(existentes) ? existentes : []).filter((x) => x.tipo === "Express").length;
    const cliente = (i) => clientes[i % clientes.length];
    const crear = async (i, tecnico, motivo) => {
        const r = await llamar("coordinador", "POST", "/giras/express", { idCliente: cliente(i).idCliente ?? cliente(i).id, idTecnico: idDe(tecnico), motivo });
        return r?.idGira ?? r?.id;
    };
    await paso("Gira express pendiente de formalizar", async () => {
        if (yaHayExpress >= 1) return "omitido";
        await crear(3, "ricardo", "El cliente reporta que la repetidora dejó de funcionar y sus unidades no se comunican con la base.");
    });
    await paso("Gira express formalizada", async () => {
        if (yaHayExpress >= 2) return "omitido";
        const id = await crear(4, "ignacio", "Radio de la gerencia sin señal; el cliente pide atención el mismo día.");
        const idVehiculo = vehiculos[vehiculos.length - 1]?.id ?? vehiculos[vehiculos.length - 1]?.idVehiculo;
        await llamar("coordinador", "PUT", `/giras/${id}/formalizar`, {
            nombre: "Atención urgente de radio sin señal", objetivo: "Diagnóstico en sitio del radio sin señal y reemplazo de antena si hace falta.",
            idVehiculo, tecnicos: [idDe("ignacio")], confirmarTecnicosOcupados: true,
        });
    });
}

// ---------- Ejecución ----------
(async () => {
    console.log(`Cargando datos de demostración en ${API}`);
    try {
        const ping = await fetch(`${API}/ping`).catch(() => null);
        if (!ping) throw new Error("No se pudo conectar con la API. Inicie la API antes de ejecutar este script.");
    } catch (e) {
        console.error(e.message);
        process.exit(1);
    }

    // Comprobación previa: un solo intento de inicio de sesión por cuenta, antes de crear nada.
    // Así una contraseña distinta no gasta los 3 intentos de cada cuenta ni deja la carga a medias.
    const sinAcceso = [];
    for (const rol of Object.keys(CUENTAS)) {
        try { await cabeceras(rol); } catch (e) { sinAcceso.push(`${rol} (${CUENTAS[rol][0]}): ${e.message}`); }
    }
    if (sinAcceso.length) {
        console.error("No se puede iniciar sesión con estas cuentas, no se creó nada:");
        sinAcceso.forEach((f) => console.error(" - " + f));
        console.error("Indique su contraseña con SIGRA_CLAVE_<ROL> (ADMIN, COORDINADOR, RICARDO, IGNACIO, VENDEDOR, RECEPCION) o SIGRA_CLAVE_TODAS.");
        process.exit(1);
    }

    const etapas = [
        ["inventario", etapaInventario], ["contratos", etapaContratos], ["baterias", etapaBaterias], ["repetidoras", etapaRepetidoras],
        ["contactos", etapaContactos], ["frecuencias", etapaFrecuencias], ["tickets", etapaTickets], ["giras", etapaGiras], ["girasexpress", etapaGirasExpress], ["stock", etapaStock], ["demo", etapaDemo],
    ];
    for (const [nombre, funcion] of etapas) {
        if (!corre(nombre)) continue;
        try { await funcion(); } catch (e) { resumen.fallo += 1; fallos.push(`${nombre}: ${e.message}`); console.log(`  ✖ Etapa ${nombre}: ${e.message}`); }
    }

    console.log(`\nResumen: ${resumen.creado} creado(s), ${resumen.omitido} ya existían, ${resumen.fallo} con error.`);
    if (fallos.length) { console.log("\nErrores:"); fallos.forEach((f) => console.log(" - " + f)); process.exitCode = 1; }
})();
