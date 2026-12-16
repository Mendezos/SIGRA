// Nombre visible de cada tipo de gira. "Programada" sola se confundía con un estado.
export const NOMBRE_TIPO_GIRA = { Programada: "Mantenimiento programado", Express: "Express (emergencia)", Instalacion: "Instalación de repetidora" };

export const nombreTipoGira = (tipo) => NOMBRE_TIPO_GIRA[tipo] ?? tipo;
